using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BAGachaSimulator;

internal class EmptyObject : object
{
    override public string ToString()
    {
        return "";
    }

    static EmptyObject Instance = new EmptyObject();
    public static EmptyObject Empty => Instance;
}

internal struct EmptyStruct
{
    
}
