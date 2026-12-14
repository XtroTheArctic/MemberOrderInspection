using JetBrains.Application.Settings;
using JetBrains.ReSharper.Resources.Settings;

namespace Atesh.MemberOrderInspection
{
    [SettingsKey(typeof(CodeInspectionSettings), "Atesh")]
    public class AteshSettings
    {
        [SettingsEntry(true, "Treat public declarations in library projects as implicitly used")]
        public bool TreatPublicLibraryDeclarationsAsImplicitlyUsed;
    }
}