using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

[assembly: InternalsVisibleTo("UserSim")]
[assembly: InternalsVisibleTo("UserAnalyzer")]
[assembly: InternalsVisibleTo("UserStage")]

namespace BAGachaSimulator;

internal sealed class Scripter : IDisposable
{
    public static void BindCombobox(ComboBox cmb,string rootpath)
    {
        string[] files = Directory.GetFiles(rootpath, "*.cs", SearchOption.TopDirectoryOnly);
        cmb.DataSource = files.Select(x => new
        {
            Name = Path.GetFileName(x),
            Path = x
        }).ToList();
        cmb.DisplayMember = "Name";
        cmb.ValueMember = "Path";
    }

    // 弱键表：不会阻止 Assembly 被 GC 回收，程序集卸载后 PE 字节数组自动释放
    private static readonly ConditionalWeakTable<Assembly, byte[]> InMemoryAssemblies = new();

    // 静态缓存宿主与 BCL 的元数据引用，避免反复编译时重复解析磁盘 PE 文件
    private static readonly Lazy<List<PortableExecutableReference>> HostReferences = new(BuildHostReferences);

    private readonly string[] _fnames;
    private readonly string _assName;
    private ScriptLoadContext? _alc;
    private Assembly? _ass;
    private bool _disposed;

    public Assembly CompiledAssembly => _ass ?? throw new InvalidOperationException("脚本尚未编译或已卸载。");

    public Scripter(string[] fnames, string ass_name)
    {
        _fnames = fnames;
        _assName = ass_name;
    }

    public void CompileScript(IReadOnlyList<Assembly>? extrarefers = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        // 若重复编译，先卸载旧上下文
        UnloadInternal();

        // 1. 解析源码
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        var syntaxTrees = new List<SyntaxTree>(_fnames.Length);

        foreach (var fname in _fnames)
        {
            if (!File.Exists(fname))
                throw new FileNotFoundException($"找不到脚本文件: {fname}", fname);

            string code = File.ReadAllText(fname, Encoding.UTF8);
            syntaxTrees.Add(CSharpSyntaxTree.ParseText(code, parseOptions, path: fname, encoding: Encoding.UTF8));
        }

        // 2. 收集依赖
        var references = CollectMetadataReferences(extrarefers);

        // 3. 编译
        var compilation = CSharpCompilation.Create(
            assemblyName: _assName,
            syntaxTrees: syntaxTrees,
            references: references,
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                optimizationLevel: OptimizationLevel.Debug));

        using var peStream = new MemoryStream();
        using var pdbStream = new MemoryStream();
        var emitOptions = new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb);

        EmitResult result = compilation.Emit(peStream, pdbStream, options: emitOptions);
        if (!result.Success)
        {
            var errors = result.Diagnostics
                .Where(d => d.IsWarningAsError || d.Severity == DiagnosticSeverity.Error)
                .Select(d => d.ToString());

            throw new InvalidOperationException(
                $"编译程序集 [{_assName}] 失败:\n{string.Join(Environment.NewLine, errors)}");
        }

        byte[] peBytes = peStream.ToArray();

        // 4. 加载到可回收 AssemblyLoadContext（注意重置流位置）
        peStream.Position = 0;
        pdbStream.Position = 0;

        _alc = new ScriptLoadContext(_assName, extrarefers);
        _ass = _alc.LoadFromStream(peStream, pdbStream);
        InMemoryAssemblies.AddOrUpdate(_ass, peBytes);
    }

    public T CreateObject<T>(string typeName, params object[] args)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_ass == null)
            throw new InvalidOperationException("脚本尚未编译。");

        Type? type = _ass.GetType(typeName);
        if (type == null)
            throw new Exception($"类型 {typeName} 未找到！");
        return (T)Activator.CreateInstance(type, args)!;
    }

    /// <summary>
    /// 卸载程序集上下文，并返回一个可用于验证回收状态的弱引用。
    /// </summary>
    public WeakReference? UnloadAndTrack()
    {
        WeakReference? tracker = _alc != null ? new WeakReference(_alc, trackResurrection: true) : null;
        UnloadInternal();
        return tracker;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        UnloadInternal();
    }

    private void UnloadInternal()
    {
        if (_alc != null)
        {
            _alc.ClearExtraReferences();
            _alc.Unload();
            _alc = null;
        }
        _ass = null;
    }

    private List<MetadataReference> CollectMetadataReferences(IReadOnlyList<Assembly>? extrarefers)
    {
        var references = new List<MetadataReference>(HostReferences.Value.Count + (extrarefers?.Count ?? 0));
        var addedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var hostRef in HostReferences.Value)
        {
            if (hostRef.FilePath != null &&
                string.Equals(Path.GetFileNameWithoutExtension(hostRef.FilePath), _assName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            references.Add(hostRef);
            if (hostRef.FilePath != null)
                addedPaths.Add(hostRef.FilePath);
        }

        if (extrarefers != null)
        {
            foreach (var extra in extrarefers)
            {
                if (extra == null || extra.IsDynamic)
                    continue;
                if (string.Equals(extra.GetName().Name, _assName, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!string.IsNullOrWhiteSpace(extra.Location) && File.Exists(extra.Location))
                {
                    if (addedPaths.Add(extra.Location))
                        references.Add(MetadataReference.CreateFromFile(extra.Location));
                }
                else if (InMemoryAssemblies.TryGetValue(extra, out var peBytes))
                {
                    references.Add(MetadataReference.CreateFromImage(peBytes));
                }
            }
        }

        return references;
    }

    private static List<PortableExecutableReference> BuildHostReferences()
    {
        var refs = new List<PortableExecutableReference>();
        var addedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAdd(string? path)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path) && addedPaths.Add(path))
                refs.Add(MetadataReference.CreateFromFile(path));
        }

        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa)
        {
            foreach (var path in tpa.Split(Path.PathSeparator))
                TryAdd(path);
        }

        var current = Assembly.GetExecutingAssembly();
        TryAdd(current.Location);
        foreach (var refName in current.GetReferencedAssemblies())
        {
            try { TryAdd(Assembly.Load(refName).Location); }
            catch { }
        }

        foreach (var loaded in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (!loaded.IsDynamic)
                TryAdd(loaded.Location);
        }

        return refs;
    }

    private sealed class ScriptLoadContext : AssemblyLoadContext
    {
        private readonly Dictionary<string, Assembly> _extraMap = new(StringComparer.OrdinalIgnoreCase);

        public ScriptLoadContext(string name, IReadOnlyList<Assembly>? extrarefers)
            : base(name, isCollectible: true)
        {
            if (extrarefers != null)
            {
                foreach (var asm in extrarefers)
                {
                    var simpleName = asm.GetName().Name;
                    if (!string.IsNullOrEmpty(simpleName))
                        _extraMap[simpleName] = asm;
                }
            }
        }

        public void ClearExtraReferences() => _extraMap.Clear();

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            // 优先从 extrarefers 解析（支持跨可回收 ALC 引用）
            if (assemblyName.Name != null && _extraMap.TryGetValue(assemblyName.Name, out var extra))
                return extra;

            // 返回 null 回退到 AssemblyLoadContext.Default（宿主和 BCL）
            return null;
        }
    }
}