using System.Reflection;

namespace  SAM.Core
{
    public static partial class Query
    {
        /// <summary>
        /// Resources directory next to SAM.Core.dll: &lt;assembly folder&gt;\resources.
        /// Resources ship with the NuGet package (contentFiles) and are not looked up in the user profile.
        /// </summary>
        public static string ResourcesDirectory(this Setting setting)
        {
            if (setting == null)
                return null;

            string resourcesDirectoryName = setting?.GetValue<string>(CoreSettingParameter.ResourcesDirectoryName);
            if (string.IsNullOrWhiteSpace(resourcesDirectoryName))
                return null;

            string assemblyDirectory = ExecutingAssemblyDirectory();
            if (string.IsNullOrWhiteSpace(assemblyDirectory))
                return null;

            return System.IO.Path.Combine(assemblyDirectory, resourcesDirectoryName);
        }

        public static string ResourcesDirectory()
        {
            return ResourcesDirectory(ActiveSetting.Setting);
        }

        /// <summary>
        /// Resources directory for a SAM assembly, next to that assembly:
        /// &lt;assembly folder&gt;\resources\&lt;name without "SAM."&gt;, e.g. ...\resources\Analytical.
        /// Resources ship with the NuGet package (contentFiles) and are not looked up in the user profile.
        /// </summary>
        public static string ResourcesDirectory(this Setting setting, Assembly assembly)
        {
            if (setting == null || assembly == null)
                return null;

            string resourcesDirectoryName = setting?.GetValue<string>(CoreSettingParameter.ResourcesDirectoryName);
            if (string.IsNullOrWhiteSpace(resourcesDirectoryName))
                return null;

            string name = assembly.GetName().Name;
            if (name.StartsWith("SAM."))
                name = name.Substring(4);

            name = name.Replace('.', System.IO.Path.DirectorySeparatorChar);

            string assemblyDirectory = AssemblyDirectory(assembly);
            if (string.IsNullOrWhiteSpace(assemblyDirectory))
                assemblyDirectory = ExecutingAssemblyDirectory();

            if (string.IsNullOrWhiteSpace(assemblyDirectory))
                return null;

            return System.IO.Path.Combine(assemblyDirectory, resourcesDirectoryName, name);
        }

        public static string ResourcesDirectory(Assembly assembly)
        {
            return ResourcesDirectory(ActiveSetting.Setting, assembly);
        }
    }
}