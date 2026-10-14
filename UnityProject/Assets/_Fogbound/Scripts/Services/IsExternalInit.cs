#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    // Unity's .NET Standard 2.1 profile lacks this marker type; C# 9 `init` accessors and records need it.
    internal static class IsExternalInit { }
}
#endif
