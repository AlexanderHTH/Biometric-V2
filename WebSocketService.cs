using BiometricService.API;
using SuperSocket.SocketBase;
using SuperSocket.SocketEngine;
using System.Collections.Generic;
using System.ServiceProcess;

namespace BiometricService
{
    partial class WebSocketService : ServiceBase
    {
        private static List<string> tasks = new List<string>();
        private IBootstrap m_Bootstrap;
        private static DeviceCommandApiHost _apiHost = new DeviceCommandApiHost($"http://+:{SettingsProvider.APIServer_Port}/");
        public WebSocketService()
        {
            InitializeComponent();
            this.m_Bootstrap = BootstrapFactory.CreateBootstrap();
        }
        protected override void OnStart(string[] args)
        {
            if (this.m_Bootstrap.Initialize())
            {

                _apiHost.Start();
                this.m_Bootstrap.Start();
                foreach (IWorkItem server in m_Bootstrap.AppServers)
                {
                    WebSocketLoader.Setup(server);
                    if (server.State == ServerState.Running)
                    {
                        LogHelper.Info(string.Format("{0} has been started", server.Name));
                    }
                    else
                    {
                        LogHelper.Info(string.Format("{0} failed to start", server.Name));
                    }
                }
            }
        }

        protected override void OnStop()
        {
            foreach (IWorkItem server in m_Bootstrap.AppServers)
            {
                server.Stop();
            }
            this.m_Bootstrap.Stop();
            _apiHost.Stop();
        }
        protected override void OnShutdown()
        {
            foreach (IWorkItem server in m_Bootstrap.AppServers)
            {
                server.Stop();
            }
            this.m_Bootstrap.Stop();
            _apiHost.Stop();
        }
    }
}
