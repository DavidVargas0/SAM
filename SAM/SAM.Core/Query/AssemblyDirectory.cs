using System;
using System.Reflection;

namespace SAM.Core
{
    public static partial class Query
    {
        /// <summary>
        /// Returns the folder the given assembly was loaded from.
        /// Uses Assembly.Location and falls back to Assembly.CodeBase (Location is empty for assemblies loaded from bytes).
        /// </summary>
        /// <param name="assembly">Assembly</param>
        /// <returns>Directory path or null</returns>
        public static string AssemblyDirectory(this Assembly assembly)
        {
            if (assembly == null)
                return null;

            string path = null;

            try
            {
                path = assembly.Location;
            }
            catch (NotSupportedException)
            {
                path = null;
            }

            if (string.IsNullOrEmpty(path))
            {
#pragma warning disable SYSLIB0012 // CodeBase is obsolete but still the only fallback when Location is empty
                string codeBase = null;
                try
                {
                    codeBase = assembly.CodeBase;
                }
                catch (NotSupportedException)
                {
                    codeBase = null;
                }
#pragma warning restore SYSLIB0012

                if (string.IsNullOrEmpty(codeBase))
                    return null;

                path = Uri.UnescapeDataString(new UriBuilder(codeBase).Path);
            }

            if (string.IsNullOrEmpty(path))
                return null;

            return System.IO.Path.GetDirectoryName(path);
        }
    }
}
