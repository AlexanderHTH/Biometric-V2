using BiometricService;
using BiometricService.API;
using Newtonsoft.Json.Linq;
using SuperWebSocket;
using System;
using System.IO;

namespace BiometricService
{
    public class LogHelper
    {
        private static string logPath = string.Empty;
        public static string LogPath
        {
            get
            {
                if (logPath == string.Empty)
                {
                    logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
                }
                return logPath;
            }
            set { logPath = value; }
        }

        private static void WriteLog(string msg, string sn = "")
        {
            System.IO.StreamWriter sw = null;
            try
            {
                string currentPath = LogPath;
                if (string.IsNullOrEmpty(sn) == false) currentPath = Path.Combine(currentPath, sn);
                if (System.IO.Directory.Exists(currentPath) == false) System.IO.Directory.CreateDirectory(currentPath);
                //string content =DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss:]:") + msg;
                sw = new System.IO.StreamWriter(currentPath + "/" + DateTime.Now.ToString("yyyyMMdd") + ".Log", true);
                sw.WriteLine(msg);
            }
            catch
            { }
            finally
            {
                sw.Close();
            }
        }

        private enum FlowType
        {
            Send,
            Recive
        }
        private static void FlowLog(FlowType folowType, string msg, string sn = "")
        {
            System.IO.StreamWriter sw;
            try
            {
                string currentPath = LogPath;
                if (string.IsNullOrEmpty(sn) == false)
                {
                    currentPath = Path.Combine(currentPath, sn);
                }
                if (System.IO.Directory.Exists(currentPath) == false)
                    System.IO.Directory.CreateDirectory(currentPath);
                string content;
                if (folowType == FlowType.Send)
                {
                    content = "Send:>>>>>>>>>>>>>>>>>>> \r\n" + DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss:]") + msg;
                }
                else
                {
                    content = "Recv:<<<<<<<<<<<<<<<<<<< \r\n" + DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss:]:") + msg;
                }
                sw = new System.IO.StreamWriter(currentPath + "/Flow_" + DateTime.Now.ToString("yyyyMMdd") + ".Log", true);
                sw.WriteLine(content);
            }
            catch
            { }
            finally
            {
                // sw.Close();
            }

        }

        public static void Send(string message, string sn = "")
        {
            Console.WriteLine("Send:>>>>>>>>>>>>>>>>>>>>");
            string msg = string.Format("{0}[Info]{1}{2}", DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), string.IsNullOrEmpty(sn) ? sn : "[" + sn + "]", message);
            Console.WriteLine(msg);
            FlowLog(FlowType.Send, msg, sn);
        }

        public static void Receive(string message, string sn = "")
        {
            Console.WriteLine("Recv:<<<<<<<<<<<<<<<<<<<<");
            string msg = string.Format("{0}[Info]{1}{2}", DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), string.IsNullOrEmpty(sn) ? sn : "[" + sn + "]", message);
            Console.WriteLine(msg);
            FlowLog(FlowType.Recive, msg, sn);
        }

        public static void Error(string message, string sn = "")
        {
            string msg = string.Format("{0}[Error]{1}{2}", DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), string.IsNullOrEmpty(sn) ? sn : "[" + sn + "]", message);
            Console.WriteLine(msg);
            WriteLog(msg, sn);
        }
        public static void Info(string message, string sn = "")
        {
            string msg = string.Format("{0}[Info]{1}{2}", DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), string.IsNullOrEmpty(sn) ? sn : "[" + sn + "]", message);
            Console.WriteLine(msg);
            WriteLog(msg, sn);
        }
        public static string Encoding_gb2312_utf8(string text)
        {
            System.Text.Encoding utf8, gb2312;
            gb2312 = System.Text.Encoding.GetEncoding("gb2312");
            utf8 = System.Text.Encoding.GetEncoding("utf-8");
            byte[] gb;
            gb = gb2312.GetBytes(text);
            gb = System.Text.Encoding.Convert(gb2312, utf8, gb);
            return utf8.GetString(gb);
        }

        public static string Encoding_utf8_gb2312(string text)
        {
            System.Text.Encoding utf8, gb2312;
            utf8 = System.Text.Encoding.GetEncoding("utf-8");
            gb2312 = System.Text.Encoding.GetEncoding("gb2312");
            byte[] utf;
            utf = utf8.GetBytes(text);
            utf = System.Text.Encoding.Convert(utf8, gb2312, utf);
            return gb2312.GetString(utf);
        }
    }
}






//private void WebSocketServer_NewMessageReceived(WebSocketSession session, string message)
//{
//    Console.WriteLine(webSocketServer.GetAllSessions().Count() + "msg:" + message.Length);
//    LogHelper.Receive("MessageReceived[" + session.RemoteEndPoint + "],Message:" + message);
//    try
//    {
//        JObject jsonMsg = JObject.Parse(message);
//        string cmd = jsonMsg.Value<string>("cmd");
//        string ret = jsonMsg.Value<string>("ret");
//        string strRespone = string.Empty;
//        if (string.IsNullOrEmpty(cmd) == false) //client active send data
//        {
//            ApiClient.CallAPI(cmd, message);
//            int enrollid = 0;
//            switch (cmd)
//            {
//                case "reg":
//                    ...
//                    break;
//                case "sendlog":
//                    ...
//                    break;
//                case "senduser":
//                    ...
//                    break;
//                default:
//                    break;
//            }
//        }
//        else if (string.IsNullOrEmpty(ret) == false) //server send cmd and rec data
//        {
//            switch (ret)
//            {
//                case "getuserlist":
//                    ...
//                    break;
//                case "getuserinfo":
//                    ...
//                    break;
//                case "getallusers":
//                    ...
//                    break;
//                case "setuserinfo":
//                    ...
//                    break;
//                case "deleteuser":
//                    ...
//                    break;
//                case "cleanuser":
//                    ...
//                    break;
//                case "getusername":
//                    ...
//                    break;
//                case "setusername":
//                    ...
//                    break;
//                case "getnewlog":
//                    ...
//                    break;
//                case "getalllog":
//                    ...
//                    break;
//                case "cleanlog":
//                    ...
//                    break;
//                case "initsys":
//                    ...
//                    break;
//                case "cleanadmin":
//                    ...
//                    break;
//                case "setdevinfo":
//                    ...
//                    break;
//                case "getdevinfo":
//                    ...
//                    break;
//                case "opendoor":
//                    ..
//                    break;
//                case "setdevlock":
//                    ...
//                    break;
//                case "getdevlock":
//                    ...
//                    break;
//                case "getuserlock":
//                    ...
//                    break;
//                case "setuserlock":
//                    ...
//                    break;
//                case "deleteuserlock":
//                    ...
//                    break;
//                case "cleanuserlock":
//                    ...
//                    break;
//                case "disabledevice":
//                    ...
//                    break;
//                case "enabledevice":
//                    ...
//                    break;
//                case "getholiday":
//                    ...
//                    break;
//                case "setholiday":
//                    ...
//                    break;
//                case "deleteholiday":
//                    break;
//                case "cleanholiday":
//                    break;
//                default:
//                    break;
//            }

//        }
//    }
//    catch (Exception ex)
//    {
//        LogHelper.Error(ex.Message);
//    }
//}
