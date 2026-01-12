namespace BiometricService
{
    partial class ProjectInstaller
    {
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.serviceProcessInstaller = new System.ServiceProcess.ServiceProcessInstaller();
            this.webSocketServiceInstaller = new System.ServiceProcess.ServiceInstaller();
            // 
            // serviceProcessInstaller
            // 
            this.serviceProcessInstaller.Account = System.ServiceProcess.ServiceAccount.LocalService;
            this.serviceProcessInstaller.Password = null;
            this.serviceProcessInstaller.Username = null;
            // 
            // webSocketServiceInstaller
            // 
            this.webSocketServiceInstaller.Description = "Receives attendance data sent from biometric devices";
            this.webSocketServiceInstaller.DisplayName = "TQ Attendance Adapter";
            this.webSocketServiceInstaller.ServiceName = "WebSocketService";
            this.webSocketServiceInstaller.StartType = System.ServiceProcess.ServiceStartMode.Automatic;
            // 
            // ProjectInstaller
            // 
            this.Installers.AddRange(new System.Configuration.Install.Installer[] {
            this.serviceProcessInstaller,
            this.webSocketServiceInstaller});

        }

        private System.ServiceProcess.ServiceProcessInstaller serviceProcessInstaller;
        public System.ServiceProcess.ServiceInstaller webSocketServiceInstaller;
    }
}