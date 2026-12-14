using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;

internal class MyDictionary<TK,TV> : Dictionary<TK, TV>, IDictionary<TK, TV>, IReadOnlyDictionary<TK, TV>
    where TK : notnull
{
    public new TV this[TK key] 
    {
        get
        {
            if (!base.ContainsKey(key))
                base[key] = default!;
            return base[key];
        }
        set
        {
            base[key] = value;
        }
    }
}
