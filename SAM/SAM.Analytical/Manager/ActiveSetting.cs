using SAM.Core;
using System.Reflection;

namespace SAM.Analytical
{
    public static partial class ActiveSetting
    {
        private static Setting setting = Load();

        private static Setting Load()
        {
            Setting setting = ActiveManager.GetSetting(Assembly.GetExecutingAssembly());
            if (setting == null)
                setting = GetDefault();

            return setting;
        }

        public static Setting Setting
        {
            get
            {
                return setting;
            }
        }

        public static Setting GetDefault()
        {
            Setting result = new Setting(Assembly.GetExecutingAssembly());

            //File Names
            result.SetValue(AnalyticalSettingParameter.DefaultMaterialLibraryFileName, "SAM_MaterialLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultConstructionLibraryFileName, "SAM_ConstructionLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultApertureConstructionLibraryFileName, "SAM_ApertureConstructionLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultGasMaterialLibraryFileName, "SAM_GasMaterialLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultInternalConditionLibraryFileName, "SAM_InternalConditionLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultDegreeOfActivityLibraryFileName, "SAM_DegreeOfActivityLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultProfileLibraryFileName, "SAM_ProfileLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.InternaConditionTextMaplFileName, "SAM_InternalConditionTextMap.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultSystemTypeLibraryFileName, "SAM_SystemTypeLibrary.JSON");

            result.SetValue(AnalyticalSettingParameter.DefaultHostPartitionTypeLibraryFileName, "SAM_HostPartitionTypeLibrary.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultOpeningTypeLibraryFileName, "SAM_OpeningTypeLibrary.JSON");

            result.SetValue(AnalyticalSettingParameter.DefaultInternaConditionTextMaplFileName_TM59, "SAM_InternalConditionTextMap_TM59.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultInternalConditionLibraryFileName_TM59, "SAM_InternalConditionLibrary_TM59.JSON");
            result.SetValue(AnalyticalSettingParameter.DefaultProfileLibraryFileName_TM59, "SAM_ProfileLibrary_TM59.JSON");

            result.SetValue(AnalyticalSettingParameter.DefaultNCMNameCollectionFileName, "SAM_NCMNameCollection.JSON");

            result.SetValue(AnalyticalSettingParameter.DefaultMergeSettingsFileName, "SAM_MergeSettings.JSON");

            // Default libraries are compiled into SAM.Analytical.dll (see SAM.Analytical.csproj, EmbeddedResource),
            // so they are always available regardless of where the DLL is deployed.
            SetEmbeddedValue<ConstructionLibrary>(result, AnalyticalSettingParameter.DefaultConstructionLibraryFileName, AnalyticalSettingParameter.DefaultConstructionLibrary);
            SetEmbeddedValue<MaterialLibrary>(result, AnalyticalSettingParameter.DefaultMaterialLibraryFileName, AnalyticalSettingParameter.DefaultMaterialLibrary);
            SetEmbeddedValue<MaterialLibrary>(result, AnalyticalSettingParameter.DefaultGasMaterialLibraryFileName, AnalyticalSettingParameter.DefaultGasMaterialLibrary);
            SetEmbeddedValue<ApertureConstructionLibrary>(result, AnalyticalSettingParameter.DefaultApertureConstructionLibraryFileName, AnalyticalSettingParameter.DefaultApertureConstructionLibrary);
            SetEmbeddedValue<InternalConditionLibrary>(result, AnalyticalSettingParameter.DefaultInternalConditionLibraryFileName, AnalyticalSettingParameter.DefaultInternalConditionLibrary);
            SetEmbeddedValue<DegreeOfActivityLibrary>(result, AnalyticalSettingParameter.DefaultDegreeOfActivityLibraryFileName, AnalyticalSettingParameter.DefaultDegreeOfActivityLibrary);
            SetEmbeddedValue<ProfileLibrary>(result, AnalyticalSettingParameter.DefaultProfileLibraryFileName, AnalyticalSettingParameter.DefaultProfileLibrary);
            SetEmbeddedValue<TextMap>(result, AnalyticalSettingParameter.InternaConditionTextMaplFileName, AnalyticalSettingParameter.InternalConditionTextMap);
            SetEmbeddedValue<SystemTypeLibrary>(result, AnalyticalSettingParameter.DefaultSystemTypeLibraryFileName, AnalyticalSettingParameter.DefaultSystemTypeLibrary);
            SetEmbeddedValue<HostPartitionTypeLibrary>(result, AnalyticalSettingParameter.DefaultHostPartitionTypeLibraryFileName, AnalyticalSettingParameter.DefaultHostPartitionTypeLibrary);
            SetEmbeddedValue<OpeningTypeLibrary>(result, AnalyticalSettingParameter.DefaultOpeningTypeLibraryFileName, AnalyticalSettingParameter.DefaultOpeningTypeLibrary);
            SetEmbeddedValue<InternalConditionLibrary>(result, AnalyticalSettingParameter.DefaultInternalConditionLibraryFileName_TM59, AnalyticalSettingParameter.DefaultInternalConditionLibrary_TM59);
            SetEmbeddedValue<TextMap>(result, AnalyticalSettingParameter.DefaultInternaConditionTextMaplFileName_TM59, AnalyticalSettingParameter.InternalConditionTextMap_TM59);
            SetEmbeddedValue<ProfileLibrary>(result, AnalyticalSettingParameter.DefaultProfileLibraryFileName_TM59, AnalyticalSettingParameter.DefaultProfileLibrary_TM59);
            SetEmbeddedValue<NCMNameCollection>(result, AnalyticalSettingParameter.DefaultNCMNameCollectionFileName, AnalyticalSettingParameter.DefaultNCMNameCollection);
            SetEmbeddedValue<MergeSettings>(result, AnalyticalSettingParameter.DefaultMergeSettingsFileName, AnalyticalSettingParameter.DefaultMergeSettings);

            return result;
        }

        private const string EmbeddedResourcePrefix = "SAM.Analytical.Resources.";

        /// <summary>
        /// Reads the JSON named by fileNameParameter from SAM.Analytical.dll's embedded resources and stores the object under valueParameter.
        /// Throws if the resource is missing, so a broken build shows up instead of silently empty defaults.
        /// </summary>
        private static void SetEmbeddedValue<T>(Setting setting, AnalyticalSettingParameter fileNameParameter, AnalyticalSettingParameter valueParameter) where T : IJSAMObject
        {
            if (!setting.TryGetValue(fileNameParameter, out string fileName) || string.IsNullOrWhiteSpace(fileName))
                return;

            string json = ReadEmbeddedResource(fileName);
            if (json == null)
                throw new System.IO.FileNotFoundException(string.Format("Embedded resource {0}{1} not found in {2}.", EmbeddedResourcePrefix, fileName, typeof(ActiveSetting).Assembly.GetName().Name), fileName);

            T value = Core.Create.IJSAMObject<T>(json);
            if (value != null)
                setting.SetValue(valueParameter, value);
        }

        private static string ReadEmbeddedResource(string fileName)
        {
            Assembly assembly = typeof(ActiveSetting).Assembly;

            string resourceName = EmbeddedResourcePrefix + fileName;
            if (System.Array.IndexOf(assembly.GetManifestResourceNames(), resourceName) == -1)
            {
                resourceName = System.Array.Find(assembly.GetManifestResourceNames(), x => string.Equals(x, resourceName, System.StringComparison.OrdinalIgnoreCase));
                if (resourceName == null)
                    return null;
            }

            using (System.IO.Stream stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    return null;

                using (System.IO.StreamReader streamReader = new System.IO.StreamReader(stream))
                {
                    return streamReader.ReadToEnd();
                }
            }
        }
    }
}