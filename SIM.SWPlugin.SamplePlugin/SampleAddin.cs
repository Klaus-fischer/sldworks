using SolidWorks.Interop.swconst;
using SIM.SWPlugin.Core;

namespace SIM.SWPlugin.SamplePlugin
{
    public class SampleAddin : SwAddinBase
    {
        public override string Name => "SIM Sample Plugin";

        protected override void OnStartup()
        {
            Application.Documents.ModelSaved += OnModelSaved;

            // Optional: 6 PNG-Streifen (20, 32, 40, 64, 96, 128) registrieren
            // Commands.SetIconStrips(@"Icons\strip_20.png", @"Icons\strip_32.png", @"Icons\strip_40.png", @"Icons\strip_64.png", @"Icons\strip_96.png", @"Icons\strip_128.png");

            Commands.AddRibbonButton("SIM Tools", new ShowModelInfoCommand(Application));
            Commands.AddRibbonButton("SIM Tools", new AutoCheckToggleCommand(Application));

            Commands.AddContextMenu(
                swDocumentTypes_e.swDocASSEMBLY,
                swSelectType_e.swSelCOMPONENTS,
                new ShowModelInfoCommand(Application));
        }

        private void OnModelSaved(Model model, int saveType, string fileName)
        {
            // Wird exakt 1x pro gespeichertem Dokument ausgeführt
        }

        protected override void OnShutdown()
        {
            Application.Documents.ModelSaved -= OnModelSaved;
        }
    }

    public class ShowModelInfoCommand : SwCommandBase
    {
        private readonly SolidWorksApplication _app;

        public override string Title => "Modell-Info";
        public override string Tooltip => "Zeigt den Dateipfad des aktiven Modells an";
        public override int ImageIndex => 0;

        public ShowModelInfoCommand(SolidWorksApplication app)
        {
            _app = app;
        }

        public override bool IsEnabled() => _app.ActiveModel != null;

        public override void Execute()
        {
            var path = _app.ActiveModel?.FilePath ?? "Unbekannt";
            _app.UnsafeObject.SendMsgToUser($"Aktives Modell: {path}");
        }
    }

    public class AutoCheckToggleCommand : ICheckableCommand
    {
        private readonly SolidWorksApplication _app;
        private bool _isActive = true;

        public string Title => "Auto-Check";
        public string Tooltip => "Aktiviert oder deaktiviert die automatische Prüfung";
        public int ImageIndex => 1;
        public bool IsChecked { get; private set; }

        public AutoCheckToggleCommand(SolidWorksApplication app)
        {
            _app = app;
        }

        public bool IsEnabled()
        {
            IsChecked = _isActive;
            return _app.ActiveModel != null;
        }

        public void Execute()
        {
            _isActive = !_isActive;
        }
    }
}
