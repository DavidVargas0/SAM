using System.Reflection;

namespace  SAM.Core
{
    public static partial class Query
    {
        public static string ExecutingAssemblyDirectory()
        {
            return AssemblyDirectory(Assembly.GetExecutingAssembly());
        }
    }
}
