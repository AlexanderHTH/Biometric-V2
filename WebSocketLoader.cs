using BiometricService.API;
using Newtonsoft.Json.Linq;
using SuperSocket.SocketBase;
using SuperWebSocket;
using System;
using System.Collections.Generic;
using System.Linq;


namespace BiometricService
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SdkSupportAttribute : Attribute
    {
        public bool IsSupported { get; }
        public string Notes { get; }

        public SdkSupportAttribute(bool isSupported, string notes = "")
        {
            IsSupported = isSupported;
            Notes = notes;
        }
    }
    public class WebSocketLoader
    {
        private static WebSocketServer webSocketServer;

        public static Dictionary<string, string> _registeredDevices;
        public static string g_now_sn;

        public static bool disablereturn;
        public static bool enablereturn;
        public static bool getuserlistreturn;
        public static bool getuserinfoflag;

        public static bool setuserlistreturn;
        public static bool setuserinfoflag;

        public static bool setholidayflag;

        public struct Struct_userlist
        {
            public int enrollid;
            public int backupnum;
        }

        public static Struct_userlist[] str_userlist = new Struct_userlist[20000];
        public static int userlistindex;

        public struct Struct_userinfo
        {
            public int enrollid;
            public int backupnum;
            public int admin;
            public string name;
            public uint password;
            public string fpdata;
        }

        public static Struct_userinfo tmpuserinfo;

        private WebSocketLoader(IWorkItem server)
        {
            WebSocketServer wsServer = server as WebSocketServer;
            webSocketServer = wsServer;
        }
        public static WebSocketSession GetSessionByID(string sn)
        {
            if (_registeredDevices.ContainsKey(sn)) return webSocketServer.GetAppSessionByID(_registeredDevices[sn]);
            else return null;
        }

        public static void Setup(IWorkItem server)
        {
            WebSocketLoader webSocketLoader = new WebSocketLoader(server);
            webSocketLoader.AddNewMessageReceived();
            webSocketLoader.AddNewSessionConnected();
            webSocketLoader.AddSessionClosed();
            _registeredDevices = new Dictionary<string, string>();
            _registeredDevices.Clear();
        }
        public void AddNewMessageReceived()
        {
            webSocketServer.NewMessageReceived += new SessionHandler<WebSocketSession, string>(WebSocketServer_NewMessageReceived);
        }
        public void AddNewSessionConnected()
        {
            webSocketServer.NewSessionConnected += new SessionHandler<WebSocketSession>(WebSocketServer_NewSessionConnected);
        }
        public void AddSessionClosed()
        {
            webSocketServer.SessionClosed += new SessionHandler<WebSocketSession, CloseReason>(WebSocketServer_SessionClosed);
        }
        public static void SendRaw(string sn, string json)
        {
            WebSocketSession session = GetSessionByID(sn);
            session?.Send(json);
        }
        private void WebSocketServer_NewSessionConnected(WebSocketSession session)
        {
            Console.WriteLine(webSocketServer.GetAllSessions().Count());
            LogHelper.Receive("NewConnected[" + session.RemoteEndPoint + "]");
        }
        private void WebSocketServer_SessionClosed(WebSocketSession session, CloseReason reason)
        {
            LogHelper.Receive("Closed[" + session.RemoteEndPoint + "],Reason:" + reason);

        }
        private void WebSocketServer_NewMessageReceived(WebSocketSession session, string message)
        {

            Console.WriteLine(webSocketServer.GetAllSessions().Count() + "msg:" + message.Length);
            LogHelper.Receive("MessageReceived[" + session.RemoteEndPoint + "],Message:" + message);

            try
            {
                JObject jsonMsg = JObject.Parse(message);
                string cmd = jsonMsg.Value<string>("cmd");
                string ret = jsonMsg.Value<string>("ret");
                string strRespone = string.Empty;
                if (!string.IsNullOrEmpty(cmd)) //client active send data
                {
                    ApiClient.CallAPI(cmd, message);
                    int enrollid = 0;
                    switch (cmd)
                    {
                        case "reg":
                            string sn = jsonMsg.Value<string>("sn");
                            JToken jobjectdevinfo = jsonMsg["devinfo"];
                            string modelname = jobjectdevinfo.Value<string>("modelname");
                            int usersize = jobjectdevinfo.Value<Int32>("usersize");
                            int fpsize = jobjectdevinfo.Value<Int32>("fpsize");
                            int cardsize = jobjectdevinfo.Value<Int32>("cardsize");
                            int pwdsize = jobjectdevinfo.Value<Int32>("pwdsize");
                            int logsize = jobjectdevinfo.Value<Int32>("logsize");
                            int useduser = jobjectdevinfo.Value<Int32>("useduser");
                            int usedfp = jobjectdevinfo.Value<Int32>("usedfp");
                            int usedcard = jobjectdevinfo.Value<Int32>("usedcard");
                            int usedpwd = jobjectdevinfo.Value<Int32>("usedpwd");
                            int usedlog = jobjectdevinfo.Value<Int32>("usedlog");
                            int usednewlog = jobjectdevinfo.Value<Int32>("usednewlog");
                            string fpalgo = jobjectdevinfo.Value<string>("fpalgo");
                            string firmware = jobjectdevinfo.Value<string>("firmware");
                            string devicetime = jobjectdevinfo.Value<string>("time");
                            DateTime devicetime2 = DateTime.Parse(devicetime);
                            DateTime server = DateTime.Now;
                            strRespone = "{\"ret\":\"reg\",\"result\":true,\"cloudtime\":\"" + server.ToString() + "\"}";

                            //////if refuse this machine to connect to server,the reason will display on screen
                            //string usernameutf8 = LogHelper.gb2312_utf8("余额不足,禁止使用");
                            // string usernameutf8 = LogHelper.gb2312_utf8("Insufficient balance!");
                            // strRespone = "{\"ret\":\"reg\",\"result\":false,\"reason\":\"" + usernameutf8 + "\",\"cloudtime\":\"" + server.ToString() + "\"}";


                            //////if you don't want to auto send the new add user to server ,then send:
                            // strRespone = "{\"ret\":\"reg\",\"result\":true,\"nosenduser\":true,\"cloudtime\":\"" + server.ToString() + "\"}";

                            session.Send(strRespone);
                            string nowsessionid = session.SessionID; //add session id to list      
                            g_now_sn = sn;
                            _registeredDevices.Remove(sn);
                            _registeredDevices.Add(sn, nowsessionid);
                            break;
                        case "sendlog":
                            string count = jsonMsg.Value<string>("count");
                            string logindex = jsonMsg.Value<string>("logindex"); //add 2019-3-27 for sulotion the missing logs bug
                            JToken attRecords = jsonMsg["record"];
                            foreach (JToken ss in attRecords)
                            {
                                enrollid = ss.Value<Int32>("enrollid");
                                string time = ss.Value<string>("time");
                                int mode = ss.Value<Int32>("mode");
                                int inout = ss.Value<Int32>("inout");
                                int ievent = ss.Value<Int32>("event");
                                DateTime timelog = DateTime.Parse(time);

                                if (!string.IsNullOrEmpty(ss.Value<string>("image")))
                                {
                                    string logimage = ss.Value<string>("image");
                                    byte[] lograwjpg = Convert.FromBase64String(logimage);
                                    System.IO.File.WriteAllBytes(@"C:\\EnrollPhoto\log\" + enrollid.ToString() + "-" + timelog.ToString("yyyyMMddhhmmss") + ".jpg", lograwjpg);
                                }
                            }
                            server = DateTime.Now;  //return the servertime to synchronizes the client device time
                            strRespone = "{\"ret\":\"sendlog\",\"result\":true,\"cloudtime\":\"" + server.ToString() + "\"";
                            strRespone = strRespone + ",\"access\":1"; //add the server mode to indetify the door open or not:access 1 can open, 0 can not open
                            strRespone = strRespone + ",\"message\":\"this is the reson of access\""; //if need will display at notice                        
                            strRespone = strRespone + "}";
                            session.Send(strRespone);
                            break;
                        case "senduser":
                            enrollid = jsonMsg.Value<Int32>("enrollid");
                            string username = jsonMsg.Value<string>("name");  //version v1.1 add 
                            int backupnum = jsonMsg.Value<Int32>("backupnum");
                            int admin = jsonMsg.Value<Int32>("admin");
                            if (backupnum >= 20 && backupnum < 28) //is fp
                            {
                                string fpdata = jsonMsg.Value<string>("record");
                            }
                            else if (backupnum >= 0 && backupnum < 10) //is fp
                            {
                                string fpdata = jsonMsg.Value<string>("record");
                            }
                            else if (backupnum == 10) //card
                            {
                                int carddata = jsonMsg.Value<Int32>("record");
                            }
                            else if (backupnum == 11) //pwd
                            {
                                int pwddata = jsonMsg.Value<Int32>("record");
                            }
                            else if (backupnum == 50) //aiface photo base 64
                            {
                                string photobase64 = jsonMsg.Value<string>("record");
                                byte[] rawjpg = Convert.FromBase64String(photobase64);
                                System.IO.File.WriteAllBytes(@"C:\\EnrollPhoto\" + "LF" + enrollid.ToString().PadLeft(8, '0') + ".jpg", rawjpg);
                                Console.WriteLine("pictures saving " + @"C:\EnrollPhoto\" + "LF" + enrollid.ToString().PadLeft(8, '0') + ".jpg");
                            }
                            strRespone = "{\"ret\":\"senduser\",\"result\":true,\"enrollid\":" + enrollid + ",\"backupnum\":" + backupnum + "}";
                            session.Send(strRespone);
                            break;
                        default:
                            break;
                    }
                }
                else if (!string.IsNullOrEmpty(ret)) //server send cmd and rec data
                {
                    string sn = _registeredDevices.FirstOrDefault(x => x.Value == session.SessionID).Key;
                    DeviceCommandApiHost.CompleteCall(sn, jsonMsg);
                    switch (ret)
                    {
                        case "getuserlist":
                            bool result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int count = jsonMsg.Value<Int32>("count");
                                int indexfrom = jsonMsg.Value<Int32>("from");
                                int indexto = jsonMsg.Value<Int32>("to");
                                JToken attRecords = jsonMsg["record"];
                                foreach (JToken ss in attRecords)
                                {
                                    int enrollid = ss.Value<Int32>("enrollid");
                                    int admin = ss.Value<Int32>("admin");
                                    int backupnum = ss.Value<Int32>("backupnum");
                                    str_userlist[userlistindex].enrollid = enrollid;
                                    str_userlist[userlistindex].backupnum = backupnum;
                                    userlistindex++;
                                }
                                if (indexto < count)
                                {
                                    string cmdstring;
                                    cmdstring = "{\"cmd\":\"getuserlist\",\"stn\":false}";
                                    session.Send(cmdstring);
                                }
                                else
                                {
                                    getuserlistreturn = true;
                                }
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getuserinfo":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                tmpuserinfo.enrollid = jsonMsg.Value<Int32>("enrollid");
                                tmpuserinfo.name = jsonMsg.Value<string>("name"); //add version 1.1
                                tmpuserinfo.backupnum = jsonMsg.Value<Int32>("backupnum");
                                tmpuserinfo.admin = jsonMsg.Value<Int32>("admin");
                                if (tmpuserinfo.backupnum >= 20 && tmpuserinfo.backupnum < 28) //is face
                                {
                                    tmpuserinfo.fpdata = jsonMsg.Value<string>("record");
                                }
                                else if (tmpuserinfo.backupnum >= 0 && tmpuserinfo.backupnum < 10) //is fp
                                {
                                    tmpuserinfo.fpdata = jsonMsg.Value<string>("record");
                                }
                                else if (tmpuserinfo.backupnum == 10) //card
                                {
                                    tmpuserinfo.password = jsonMsg.Value<uint>("record");
                                }
                                else if (tmpuserinfo.backupnum == 11) //pwd
                                {
                                    tmpuserinfo.password = jsonMsg.Value<uint>("record");
                                }
                                else if (tmpuserinfo.backupnum == 50) //ai face photo base 64
                                {
                                    tmpuserinfo.fpdata = jsonMsg.Value<string>("record");
                                }
                                getuserinfoflag = true;

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getallusers":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int count = jsonMsg.Value<Int32>("count");
                                int index = jsonMsg.Value<Int32>("index");
                                tmpuserinfo.enrollid = jsonMsg.Value<Int32>("enrollid");
                                tmpuserinfo.name = jsonMsg.Value<string>("name"); //add version 1.1
                                tmpuserinfo.backupnum = jsonMsg.Value<Int32>("backupnum");
                                tmpuserinfo.admin = jsonMsg.Value<Int32>("admin");
                                if (tmpuserinfo.backupnum >= 0 && tmpuserinfo.backupnum < 10) //is fp
                                {
                                    tmpuserinfo.fpdata = jsonMsg.Value<string>("record");
                                }
                                else if (tmpuserinfo.backupnum == 10) //card
                                {
                                    tmpuserinfo.password = jsonMsg.Value<uint>("record");
                                }
                                else if (tmpuserinfo.backupnum == 11) //pwd
                                {
                                    tmpuserinfo.password = jsonMsg.Value<uint>("record");
                                }
                                else if (tmpuserinfo.backupnum == 50) //is aiface base64
                                {
                                    tmpuserinfo.fpdata = jsonMsg.Value<string>("record");
                                    byte[] rawjpg = Convert.FromBase64String(tmpuserinfo.fpdata);
                                    System.IO.File.WriteAllBytes(@"C:\\EnrollPhoto\" + "LF" + tmpuserinfo.enrollid.ToString().PadLeft(8, '0') + ".jpg", rawjpg);
                                }
                                if (index < (count - 1))
                                {
                                    string cmdstring;
                                    cmdstring = "{\"cmd\":\"getallusers\",\"stn\":false}";
                                    Console.WriteLine(cmdstring);
                                    Console.WriteLine("index:" + index + ";count:" + count + ";");
                                    session.Send(cmdstring);
                                }
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "setuserinfo":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                setuserinfoflag = true;
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "deleteuser":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "cleanuser":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getusername":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                string nameutf8 = jsonMsg.Value<string>("record");
                                //utf8 change to gb2310 or ascii (option) maybe you can directly save utf8 char
                                //because http format usually is utf8
                                //var namegb2312 = LogHelper.utf8_gb2312(nameutf8);
                                Console.WriteLine(nameutf8);
                                ////////////////////////////////////////////
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "setusername":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getnewlog":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int count = jsonMsg.Value<Int32>("count");
                                int indexfrom = jsonMsg.Value<Int32>("from");
                                int indexto = jsonMsg.Value<Int32>("to");
                                JToken attRecords = jsonMsg["record"];
                                foreach (JToken ss in attRecords)
                                {
                                    int enrollid = ss.Value<Int32>("enrollid");
                                    string time = ss.Value<string>("time");
                                    int mode = ss.Value<Int32>("mode");
                                    int inout = ss.Value<Int32>("inout");
                                    int ievent = ss.Value<Int32>("event");
                                }
                                if (indexto < count)
                                {
                                    string cmdstring;
                                    cmdstring = "{\"cmd\":\"getnewlog\",\"stn\":false}";
                                    session.Send(cmdstring);
                                }

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getalllog":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int count = jsonMsg.Value<Int32>("count");
                                int indexfrom = jsonMsg.Value<Int32>("from");
                                int indexto = jsonMsg.Value<Int32>("to");
                                JToken attRecords = jsonMsg["record"];
                                foreach (JToken ss in attRecords)
                                {
                                    int enrollid = ss.Value<Int32>("enrollid");
                                    string time = ss.Value<string>("time");
                                    int mode = ss.Value<Int32>("mode");
                                    int inout = ss.Value<Int32>("inout");
                                    int ievent = ss.Value<Int32>("event");
                                }
                                if (indexto < count)
                                {
                                    string cmdstring;
                                    cmdstring = "{\"cmd\":\"getalllog\",\"stn\":false}";
                                    session.Send(cmdstring);
                                }

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "cleanlog":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "initsys":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "cleanadmin":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "setdevinfo":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getdevinfo":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int deviceid = jsonMsg.Value<Int32>("deviceid");
                                int language = jsonMsg.Value<Int32>("language");
                                int volume = jsonMsg.Value<Int32>("volume");
                                int screensaver = jsonMsg.Value<Int32>("screensaver");
                                int verifymode = jsonMsg.Value<Int32>("verifymode");
                                int sleep = jsonMsg.Value<Int32>("sleep");
                                int userfpnum = jsonMsg.Value<Int32>("userfpnum");
                                int loghint = jsonMsg.Value<Int32>("loghint");
                                int reverifytime = jsonMsg.Value<Int32>("reverifytime");
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "opendoor":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "setdevlock":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getdevlock":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int opendelay = jsonMsg.Value<Int32>("opendelay");
                                int doorsensor = jsonMsg.Value<Int32>("doorsensor");
                                int alarmdelay = jsonMsg.Value<Int32>("alarmdelay");
                                int threat = jsonMsg.Value<Int32>("threat");
                                int InputAlarm = jsonMsg.Value<Int32>("InputAlarm");
                                int antpass = jsonMsg.Value<Int32>("antpass");
                                int interlock = jsonMsg.Value<Int32>("interlock");
                                int mutiopen = jsonMsg.Value<Int32>("mutiopen");
                                int tryalarm = jsonMsg.Value<Int32>("tryalarm");
                                int tamper = jsonMsg.Value<Int32>("tamper");
                                int wgformat = jsonMsg.Value<Int32>("wgformat");
                                int wgoutput = jsonMsg.Value<Int32>("wgoutput");
                                int cardoutput = jsonMsg.Value<Int32>("cardoutput");
                                ///////////////// 
                                JToken dayzones = jsonMsg["dayzone"];
                                foreach (JToken days in dayzones)
                                {
                                    JArray day = days.Value<JArray>("day");
                                    foreach (JToken sections in day)
                                    {
                                        string section = sections.Value<string>("section");
                                        //save the message
                                    }
                                }
                                /////////////////////////////
                                JToken weekzones = jsonMsg["weekzone"];
                                foreach (JToken weeks in weekzones)
                                {
                                    JArray week = weeks.Value<JArray>("week");
                                    foreach (JToken days in week)
                                    {
                                        int day = days.Value<Int32>("day");
                                        ///////
                                        ///save the message
                                    }
                                }

                                JToken lockgroup = jsonMsg["lockgroup"]; //group //锁组合
                                foreach (JToken groups in lockgroup)
                                {
                                    int group = groups.Value<Int32>("group");
                                    ///////
                                    ///save the message
                                }
                                /////////////////////////////
                                JToken nopentimes = jsonMsg["nopentime"]; //normal opn time zone //
                                foreach (JToken days in nopentimes)
                                {
                                    int nday = days.Value<Int32>("day");
                                    ///////
                                    ///save the message
                                }

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getuserlock":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int enrollid = jsonMsg.Value<Int32>("enrollid");
                                int weekzone = jsonMsg.Value<Int32>("weekzone");
                                int group = jsonMsg.Value<Int32>("group");
                                string startime = jsonMsg.Value<string>("starttime");
                                string endtime = jsonMsg.Value<string>("endtime");
                                DateTime startime2 = DateTime.Parse(startime);
                                DateTime endtime2 = DateTime.Parse(endtime);
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "setuserlock":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "deleteuserlock":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "cleanuserlock":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {

                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "disabledevice":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                disablereturn = true;
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "enabledevice":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                enablereturn = true;
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "getholiday":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                int holidayindex = jsonMsg.Value<Int32>("index");
                                string holidayname = jsonMsg.Value<string>("name");
                                string startday = jsonMsg.Value<string>("startdate");
                                string endday = jsonMsg.Value<string>("enddate");
                                int idallcout = jsonMsg.Value<Int32>("idallcout");
                                if (idallcout > 0)
                                {
                                    int indexfrom = jsonMsg.Value<Int32>("indexfrom");
                                    int indexto = jsonMsg.Value<Int32>("indexto");
                                    JToken accessids = jsonMsg["accessid"];
                                    foreach (JToken ids in accessids)
                                    {
                                        JToken enrollid = ids;

                                    }
                                    if (indexto < idallcout)
                                    {
                                        string cmdstring;
                                        cmdstring = "{\"cmd\":\"getholiday\",\"index\":" + holidayindex.ToString() + ",\"stn\":false}";
                                        session.Send(cmdstring);
                                    }

                                }
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "setholiday":
                            result = jsonMsg.Value<bool>("result");
                            if (result == true)
                            {
                                setholidayflag = true;
                            }
                            else if (result == false)
                            {
                                int reasoncode = jsonMsg.Value<Int32>("reason");
                            }
                            break;
                        case "deleteholiday":
                            break;
                        case "cleanholiday":
                            break;
                        default:
                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                LogHelper.Error(ex.Message);
            }
        }
        [SdkSupport(true)]
        public static void GetUserList(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;

            string cmdstring;
            cmdstring = "{\"cmd\":\"getuserlist\",\"stn\":true}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetUserInfo(string sn, int enrollid, int backupnum)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;

            string cmdstring;
            cmdstring = "{\"cmd\":\"getuserinfo\",\"enrollid\":" + enrollid + ",\"backupnum\":" + backupnum + "}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetAllUsers(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getallusers\",\"stn\":true}"; //get all users
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void SetUserInfo(string sn, int enrollid, string username, int backupnum, int admin, double carddata, string fpdata)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            ////////////////////////name mustbe utf8  ,if your saved name format is utf8,you can directly send 
            string usernameutf8 = LogHelper.Encoding_gb2312_utf8(username);
            // string usernameutf8 =username;
            //////////////////////////////////////option end
            if (backupnum >= 20 && backupnum < 28) //is face
                cmdstring = "{\"cmd\":\"setuserinfo\",\"enrollid\":" + enrollid + ",\"name\":\"" + usernameutf8 + "\",\"backupnum\":" + backupnum + ",\"admin\":" + admin + ",\"record\":\"" + fpdata + "\"}";
            else if (backupnum >= 0 && backupnum < 10) //is fp
                cmdstring = "{\"cmd\":\"setuserinfo\",\"enrollid\":" + enrollid + ",\"name\":\"" + usernameutf8 + "\",\"backupnum\":" + backupnum + ",\"admin\":" + admin + ",\"record\":\"" + fpdata + "\"}";
            else if (backupnum == 10) //password
                cmdstring = "{\"cmd\":\"setuserinfo\",\"enrollid\":" + enrollid + ",\"name\":\"" + usernameutf8 + "\",\"backupnum\":" + backupnum + ",\"admin\":" + admin + ",\"record\":" + carddata + "}";
            else if (backupnum == 11) //card
                cmdstring = "{\"cmd\":\"setuserinfo\",\"enrollid\":" + enrollid + ",\"name\":\"" + usernameutf8 + "\",\"backupnum\":" + backupnum + ",\"admin\":" + admin + ",\"record\":" + carddata + "}";
            else if (backupnum == 50) //is aiface photo
                cmdstring = "{\"cmd\":\"setuserinfo\",\"enrollid\":" + enrollid + ",\"name\":\"" + usernameutf8 + "\",\"backupnum\":" + backupnum + ",\"admin\":" + admin + ",\"record\":\"" + fpdata + "\"}";
            else
                cmdstring = "";
            Console.WriteLine("setuserinfo =" + cmdstring + "len=" + cmdstring.Length);
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void DeleteUser(string sn, int enrollid, int backupnum)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"deleteuser\",\"enrollid\":" + enrollid + ",\"backupnum\":" + backupnum + "}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void CleanUser(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"cleanuser\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetUsername(string sn, int enrollid)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getusername\",\"enrollid\":" + enrollid + "}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void SetUsername(string sn, int enrolid = 1, string username = "") //max send cout <=50
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            ////////////////////////name mustbe utf8  ,if your saved name format is utf8,you can directly send 
            // string usernameutf8 = LogHelper.gb2312_utf8(username);
            //////////////////////////////////////option end
            //cmdstring = "{\"cmd\":\"setusername\",\"count\":3,\"record\":[{\"enrollid\":1,\"name\":\"" + LogHelper.Encoding_gb2312_utf8("邹春庆") + "\"},{\"enrollid\":2,\"name\":\"" + LogHelper.Encoding_gb2312_utf8("周结官") + "\"},{\"enrollid\":3,\"name\":\"" + LogHelper.Encoding_gb2312_utf8("吉川野子") + "\"}]}";
            //cmdstring = "{\"cmd\":\"setusername\",\"count\":1,\"record\":[{\"enrollid\":1,\"name\":\"" + "Türkçe" + "\"}]}";
            //cmdstring = "{\"cmd\":\"setusername\",\"count\":1,\"record\":[{\"enrollid\":1,\"name\":\"" + "ปิดเครื่อง!" + "\"}]}";
            //cmdstring = "{\"cmd\":\"setusername\",\"count\":1,\"record\":[{\"enrollid\":1,\"name\":\"" + "RFID ترمینال" + "\"}]}";
            cmdstring = "{\"cmd\":\"setusername\",\"count\":1,\"record\":[{\"enrollid\":" + enrolid.ToString() + ",\"name\":\"" + username + "\"}]}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void EnableUser(string sn, int enrollid, bool enflag) //disable or enable user
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            ////////////////////////name mustbe utf8  ,if your saved name format is utf8,you can directly send 
            // string usernameutf8 = LogHelper.gb2312_utf8(username);
            //////////////////////////////////////option end
            if (enflag) //enable user
                cmdstring = "{\"cmd\":\"enableuser\",\"enrollid\":" + enrollid + ",\"enflag\":1}";
            else //disable
                cmdstring = "{\"cmd\":\"enableuser\",\"enrollid\":" + enrollid + ",\"enflag\":0}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetNewLog(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getnewlog\",\"stn\":true}"; //get new log
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetAllLog(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null) return;
            string cmdstring = $@"{{""cmd"":""getalllog"",""stn"":true,""from"":""2000-01-01"",""to"":""{DateTime.Now:yyyy-MM-dd}""}}"; //get all log
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void CleanLog(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"cleanlog\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void InitSys(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"initsys\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void CleanAdmin(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"cleanadmin\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void SetdevInfo(string sn,int deviceid = 1,int language = 1,int volume = 8,int screensaver = 1,int verifymode = 0,int sleep = 0,int userfpnum = 3,int loghint = 1000,int reverifytime = 5,int disablemenu = 0)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"setdevinfo\",\"deviceid\":" + deviceid + ",\"language\":" + language + ",\"volume\":" + volume + ",\"screensaver\":" + screensaver + ",\"verifymode\":" + verifymode + ",\"sleep\":" + sleep + ",\"userfpnum\":" + userfpnum + ",\"loghint\":" + loghint + ",\"reverifytime\":" + reverifytime + ",\"disablemenu\":" + disablemenu + "}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetDevInfo(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getdevinfo\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void OpenDoor(string sn, int doornum = 1)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            //cmdstring = "{\"cmd\":\"opendoor\"}"; //this for normal access
            cmdstring = "{\"cmd\":\"opendoor\",\"doornum\":" + doornum + "}";  //this for access controller
            session.Send(cmdstring);
        }
        [SdkSupport(false, "Demo-only stub. Do NOT use in production.")]
        public static void SetDevLock(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            int opendelay = 5;
            int doorsensor = 0;
            int alarmdelay = 0;
            int threat = 0;
            int InputAlarm = 0;
            int antpass = 0;
            int interlock = 0;
            int mutiopen = 0;
            int tryalarm = 0;
            int tamper = 0;
            int wgformat = 0;
            int wgoutput = 0;
            int cardoutput = 0;
            cmdstring = "{\"cmd\":\"setdevlock\",\"opendelay\":" + opendelay + ",\"doorsensor\":" + doorsensor + ",\"alarmdelay\":" + alarmdelay + ",\"threat\":" + threat + ",\"InputAlarm\":" + InputAlarm + ",\"antpass\":" + antpass + ",\"interlock\":" + interlock + ",\"mutiopen\":" + mutiopen + ",\"tryalarm\":" + tryalarm + ",\"tamper\":" + tamper + ",\"wgformat\":" + wgformat + ",\"wgoutput\":" + wgoutput + ",\"cardoutput\":" + cardoutput;
            int i, j;

            //////dayzone:
            int[,,] dayzone = new int[8, 5, 4];
            dayzone.Initialize();
            //"08:00~18:00"
            for (i = 0; i < 8; i++)
            {
                dayzone[i, 0, 0] = i + 1;
                dayzone[i, 0, 1] = 0;
            }
            cmdstring = cmdstring + ",\"dayzone\":[";
            for (i = 0; i < 8; i++)
            {
                cmdstring = cmdstring + "{\"day\":[";
                for (j = 0; j < 5; j++)
                {
                    string section = string.Format("{0:D2}:{1:D2}~{2:D2}:{3:D2}", dayzone[i, j, 0], dayzone[i, j, 1], dayzone[i, j, 2], dayzone[i, j, 3]);

                    cmdstring = cmdstring + "{\"section\":\"" + section + "\"}";
                    if (j < 4)
                        cmdstring = cmdstring + ","; //the enddiong item have no ","
                }
                cmdstring = cmdstring + "]}";
                if (i < 7)
                    cmdstring = cmdstring + ",";  //the enddiong item have no ","
            }
            cmdstring = cmdstring + "]";
            ///weekzone
            int[,] weekzone = new int[8, 7];
            weekzone.Initialize();
            for (i = 0; i < 8; i++)
            {
                for (j = 0; j < 7; j++)
                    weekzone[i, j] = i * 10 + j;
            }
            cmdstring = cmdstring + ",\"weekzone\":[";
            for (i = 0; i < 8; i++)
            {
                cmdstring = cmdstring + "{\"week\":[";
                for (j = 0; j < 7; j++)
                {
                    cmdstring = cmdstring + "{\"day\":" + weekzone[i, j] + "}";
                    if (j < 6)
                        cmdstring = cmdstring + ","; //the enddiong item have no ","
                }
                cmdstring = cmdstring + "]}";
                if (i < 7)
                    cmdstring = cmdstring + ","; //the enddiong item have no ","
            }
            cmdstring = cmdstring + "]";
            ///lockgroup
            int[] lockgroup = new int[5];
            lockgroup.Initialize();
            for (i = 0; i < 5; i++)
                lockgroup[i] = i;

            cmdstring = cmdstring + ",\"lockgroup\":[";
            for (i = 0; i < 5; i++)
            {
                cmdstring = cmdstring + "{\"group\":" + lockgroup[i] + "}";
                if (i < 4)
                    cmdstring = cmdstring + ","; //the enddiong item have no ","
            }
            cmdstring = cmdstring + "]";

            ///normal open time 常开门时段
            int[] opentmezone = new int[7];
            opentmezone.Initialize();
            for (i = 0; i < 7; i++)
                opentmezone[i] = 0;

            cmdstring = cmdstring + ",\"nopentime\":[";
            for (i = 0; i < 7; i++)
            {
                cmdstring = cmdstring + "{\"day\":" + opentmezone[i] + "}";
                if (i < 6)
                    cmdstring = cmdstring + ","; //the enddiong item have no ","
            }
            cmdstring = cmdstring + "]";
            //all end
            cmdstring = cmdstring + "}";

            Console.WriteLine("send:" + cmdstring);
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void SetDevLock(string sn, int enable, int weekzone, int group, int holiday, int verifymode)
        {
            JObject msg = new JObject
            {
                ["cmd"] = "setdevlock",
                ["enable"] = enable,          // 0 / 1
                ["weekzone"] = weekzone,
                ["group"] = group,
                ["holiday"] = holiday,        // 0 / 1
                ["verifymode"] = verifymode
            };

            SendRaw(sn, msg.ToString());
        }
        [SdkSupport(true)]
        public static void GetDevLock(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getdevlock\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetUserLock(string sn, int enrollid)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getuserlock\",\"enrollid\":" + enrollid + "}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetUserLock(string sn) //max send cout <=50
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            int weekzone = 1;
            //access access controller have 4 doors
            int weekzone2 = 1;
            int weekzone3 = 1;
            int weekzone4 = 1;
            /////////////////////
            int group = 1;
            string starttime = "2020-01-01 00:00:00";
            string endtime = "2099-12-30 00:00:00";
            //this sample show id=1 set all ; id=2 jsut set weekzone; id=3 just set group;
            //this for normal access
            //cmdstring = "{\"cmd\":\"setuserlock\",\"count\":3,\"record\":[{\"enrollid\":1,\"weekzone\":" + weekzone + "},{\"enrollid\":2,\"weekzone\":" + weekzone + ",\"group\":" + group + ",\"starttime\":\"" + starttime + "\",\"endtime\":\"" + endtime + "\"},{\"enrollid\":3,\"group\":" + group + "}]}";
            //this for access access controller
            cmdstring = "{\"cmd\":\"setuserlock\",\"count\":2,\"record\":[{\"enrollid\":1,\"weekzone\":" + weekzone + ",\"weekzone2\":" + weekzone2 + ",\"weekzone3\":" + weekzone3 + ",\"weekzone4\":" + weekzone4 + ",\"group\":" + group + ",\"starttime\":\"" + starttime + "\",\"endtime\":\"" + endtime + "\"},{\"enrollid\":2,\"weekzone\":" + weekzone + ",\"weekzone2\":" + weekzone2 + ",\"weekzone3\":" + weekzone3 + ",\"weekzone4\":" + weekzone4 + ",\"group\":" + group + ",\"starttime\":\"" + starttime + "\",\"endtime\":\"" + endtime + "\"}]}";

            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void DeleteUserLock(string sn, int enrollid)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"deleteuserlock\",\"enrollid\":" + enrollid + "}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void CleanUserLock(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"cleanuserlock\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void Reboot(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"reboot\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void SetTime(string sn, string time = "")
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            DateTime server = DateTime.Now;
            cmdstring = "{\"cmd\":\"settime\",\"cloudtime\":\"" + time == "" ? server.ToString("yyyy-MM-dd HH:mm:ss") : time + "\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetTime(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"gettime\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void DisableDevice(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"disabledevice\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void EnableDevice(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"enabledevice\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetHoliday(string sn, int holidayindex)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getholiday\",\"index\":" + holidayindex.ToString() + ",\"stn\":true}";
            session.Send(cmdstring);
        }
        [SdkSupport(false, "Demo-only stub. Do NOT use in production.")]
        public static void SetHoliday(string sn, int holidayindex, bool stn, int accessidcount, int[] accessidbuf)
        {

            /////////////
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            string strstn = "true";
            if (stn == false)
                strstn = "false";

            cmdstring = "{\"cmd\":\"setholiday\",\"index\":" + holidayindex.ToString() + ",\"stn\":" + strstn + "," +
                         "\"startdate\":\"2018-09-19\",\"enddate\":\"2018-09-19\",\"name\":\"nation day\"," +
                         "\"count\":" + accessidcount.ToString() + ",\"accessid\":[";
            for (int i = 0; i < accessidcount; i++) //max 200 for one package, because the all len of one package need less then 3000
            {
                if (i == (accessidcount - 1))
                    cmdstring = cmdstring + accessidbuf[i].ToString();
                else
                    cmdstring = cmdstring + accessidbuf[i].ToString() + ",";
            }
            cmdstring = cmdstring + "]}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void SetHoliday(string sn, int index, int year, int month, int day, int type)
        {
            JObject msg = new JObject
            {
                ["cmd"] = "setholiday",
                ["index"] = index,
                ["year"] = year,
                ["month"] = month,
                ["day"] = day,
                ["type"] = type
            };

            SendRaw(sn, msg.ToString());
        }
        [SdkSupport(true)]
        public static void DeleteHoliday(string sn, int holidayindex)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"deleteholiday\",\"index\":" + holidayindex.ToString() + "}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void CleanHoliday(string sn)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"cleanholiday\"}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void AddUser(string sn, int enrollid, int backupnum, int admin, string username)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string usernameutf8 = LogHelper.Encoding_gb2312_utf8(username);
            string cmdstring;
            cmdstring = "{\"cmd\":\"adduser\",\"enrollid\":" + enrollid + ",\"backupnum\":" + backupnum + ",\"admin\":" + admin + ",\"name\":\"" + usernameutf8 + "\",\"flag\":10}";
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void SetUserProfile(string sn, int enrollid, string userprofile)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string userprofileutf8 = LogHelper.Encoding_gb2312_utf8(userprofile);
            string cmdstring;
            cmdstring = "{\"cmd\":\"setuserprofile\",\"enrollid\":" + enrollid + ",\"profile\":\"" + userprofileutf8 + "\"}"; //if enrollid=0 ,is notice ,for machine alway display
            session.Send(cmdstring);
        }
        [SdkSupport(true)]
        public static void GetUserProfile(string sn, int enrollid)
        {
            WebSocketSession session;
            session = GetSessionByID(sn);
            if (session == null)
                return;
            string cmdstring;
            cmdstring = "{\"cmd\":\"getuserprofile\",\"enrollid\":" + enrollid + "}"; //if enrollid=0 ,is notice
            session.Send(cmdstring);
        }
    }
}
