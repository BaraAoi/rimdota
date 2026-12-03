// Test double only. Never ship this assembly in the mod archive.
using System.Reflection;
[assembly: AssemblyVersion("0.0.0.0")]
namespace UnityEngine
{
    public class Object { }
    public class Texture : Object { }
    public class Texture2D : Texture { }
}
