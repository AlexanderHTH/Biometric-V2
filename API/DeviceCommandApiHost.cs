using BiometricService.API.SkdDTOs;
using BiometricService.Helpers;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BiometricService.API
{
    internal class DeviceCommandApiHost
    {
        private readonly HttpListener _listener;
        private CancellationTokenSource _cts;
        // Key format: "{sn}_{cmd}" = "{sn}_{ret}"
        public static ConcurrentDictionary<string, TaskCompletionSource<JObject>> PendingCommands = new ConcurrentDictionary<string, TaskCompletionSource<JObject>>();
        private static readonly ConcurrentDictionary<string, PagedCommandContext> RecognizedPagedCommands = new ConcurrentDictionary<string, PagedCommandContext>();
        public DeviceCommandApiHost(string prefix)
        {
            _listener = new HttpListener();
            _listener.Prefixes.Add(prefix);
        }
        private static string BuildKey(string sn, string cmd) => $"{sn}_{cmd}";

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _listener.Start();
            Task.Run(() => ListenLoop(_cts.Token));
        }

        public void Stop()
        {
            _cts.Cancel();
            _listener.Stop();
        }

        private async Task ListenLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                HttpListenerContext context = null;
                try
                {
                    context = await _listener.GetContextAsync();
                    _ = Task.Run(() => HandleRequest(context));
                }
                catch
                {
                    if (_listener.IsListening == false)
                        break;
                }
            }
        }

        internal static bool TryComplete(string sn, string ret, JObject response)
        {
            string key = BuildKey(sn, ret);
            if (PendingCommands.TryGetValue(key, out TaskCompletionSource<JObject> tcs))
            {
                tcs.TrySetResult(response);
                return true;
            }
            return false;
        }
        private static void Cleanup(string key)
        {
            RecognizedPagedCommands.TryRemove(key, out _);
            PendingCommands.TryRemove(key, out _);
        }
        public static void CompleteCall(string sn, JObject jsonMsg)
        {
            PagedCommandContext ctx;
            string ret = jsonMsg.Value<string>("ret");
            if (string.IsNullOrEmpty(ret) || string.IsNullOrEmpty(sn)) return;
            string key = BuildKey(sn, ret);
            // ---- PAGED COMMANDS (getnewlog) ----
            if (ret == "getnewlog" && RecognizedPagedCommands.TryGetValue(key, out ctx))
            {
                bool result = jsonMsg.Value<bool>("result");
                if (!result)
                {
                    ctx.Tcs.TrySetResult(jsonMsg);
                    Cleanup(key);
                    return;
                }
                int count = jsonMsg.Value<int>("count");
                int to = jsonMsg.Value<int>("to");
                if (ctx.ExpectedCount < 0) ctx.ExpectedCount = count;
                if (jsonMsg["record"] is JArray records)
                {
                    ctx.Records.AddRange(from JObject rec in records select rec);
                }
                // Need more pages → ask device
                if (to < count)
                {
                    WebSocketLoader.SendRaw(sn, new JObject { ["cmd"] = "getnewlog", ["stn"] = false }.ToString());
                    return;
                }
                // DONE → build final response
                JObject finalResponse = new JObject
                {
                    ["cmd"] = "getnewlog",
                    ["result"] = true,
                    ["count"] = ctx.Records.Count,
                    ["records"] = new JArray(ctx.Records)
                };
                ctx.Tcs.TrySetResult(finalResponse);
                Cleanup(key);
                return;
            }
            // ---- PAGED COMMANDS (getalllog) ----
            if (ret == "getalllog" && RecognizedPagedCommands.TryGetValue(key, out ctx))
            {
                bool result = jsonMsg.Value<bool>("result");
                if (!result)
                {
                    ctx.Tcs.TrySetResult(jsonMsg);
                    Cleanup(key);
                    return;
                }
                int count = jsonMsg.Value<int>("count");
                int to = jsonMsg.Value<int>("to");
                if (ctx.ExpectedCount < 0) ctx.ExpectedCount = count;
                if (jsonMsg["record"] is JArray records)
                {
                    ctx.Records.AddRange(from JObject rec in records select rec);
                }
                if (to < count)
                {
                    WebSocketLoader.SendRaw(sn, new JObject { ["cmd"] = "getalllog", ["stn"] = false }.ToString());
                    return;
                }
                JObject finalResponse = new JObject
                {
                    ["cmd"] = "getalllog",
                    ["result"] = true,
                    ["count"] = ctx.Records.Count,
                    ["records"] = new JArray(ctx.Records)
                };
                ctx.Tcs.TrySetResult(finalResponse);
                Cleanup(key);
                return;
            }
            // ---- PAGED COMMANDS (getuserlist) ----
            if (ret == "getuserlist" && RecognizedPagedCommands.TryGetValue(key, out ctx))
            {
                bool result = jsonMsg.Value<bool>("result");
                if (!result)
                {
                    ctx.Tcs.TrySetResult(jsonMsg);
                    Cleanup(key);
                    return;
                }
                int count = jsonMsg.Value<int>("count");
                int to = jsonMsg.Value<int>("to");
                if (ctx.ExpectedCount < 0) ctx.ExpectedCount = count;
                if (jsonMsg["record"] is JArray records)
                {
                    ctx.Records.AddRange(from JObject rec in records select rec);
                }
                if (to < count)
                {
                    WebSocketLoader.SendRaw(sn, new JObject { ["cmd"] = "getuserlist", ["stn"] = false }.ToString());
                    return;
                }
                JObject finalResponse = new JObject
                {
                    ["cmd"] = "getuserlist",
                    ["result"] = true,
                    ["count"] = ctx.Records.Count,
                    ["records"] = new JArray(ctx.Records)
                };
                ctx.Tcs.TrySetResult(finalResponse);
                Cleanup(key);
                return;
            }
            // ---- PAGED COMMANDS (getallusers) ----
            if (ret == "getallusers" && RecognizedPagedCommands.TryGetValue(key, out ctx))
            {
                bool result = jsonMsg.Value<bool>("result");
                if (!result)
                {
                    ctx.Tcs.TrySetResult(jsonMsg);
                    Cleanup(key);
                    return;
                }
                int count = jsonMsg.Value<int>("count");
                int to = jsonMsg.Value<int>("to");
                if (ctx.ExpectedCount < 0) ctx.ExpectedCount = count;
                if (jsonMsg["record"] is JArray records)
                {
                    ctx.Records.AddRange(from JObject rec in records select rec);
                }
                if (to < count)
                {
                    WebSocketLoader.SendRaw(sn, new JObject { ["cmd"] = "getallusers", ["stn"] = false }.ToString());
                    return;
                }
                JObject finalResponse = new JObject
                {
                    ["cmd"] = "getallusers",
                    ["result"] = true,
                    ["count"] = ctx.Records.Count,
                    ["records"] = new JArray(ctx.Records)
                };

                ctx.Tcs.TrySetResult(finalResponse);
                Cleanup(key);
                return;
            }
            // ---- NORMAL COMMANDS ----
            if (PendingCommands.TryRemove(key, out TaskCompletionSource<JObject> tcs))
            {
                tcs.TrySetResult(jsonMsg);
            }
        }
        private async Task HandleRequest(HttpListenerContext context)
        {
            string key = "";
            byte[] errorBytes;
            try
            {
                if (context.Request.HttpMethod != "POST")
                {
                    context.Response.StatusCode = 405;
                    context.Response.Close();
                    return;
                }
                // Expected: /device/{sn}/command/{cmd}
                string[] segments = context.Request.Url.AbsolutePath.Trim('/').Split('/');
                if (segments.Length != 4 || segments[0] != "device" || segments[2] != "command")
                {
                    context.Response.StatusCode = 404;
                    errorBytes = Encoding.UTF8.GetBytes("Device error handling (device, command) API route segments.");
                    await context.Response.OutputStream.WriteAsync(errorBytes, 0, errorBytes.Length);
                    context.Response.Close();
                    return;
                }
                string sn = segments[1];
                string cmd = segments[3];
                SuperWebSocket.WebSocketSession session = WebSocketLoader.GetSessionByID(sn);
                if (session == null)
                {
                    context.Response.StatusCode = 404;
                    errorBytes = Encoding.UTF8.GetBytes($"Device ({sn}) not connected.");
                    await context.Response.OutputStream.WriteAsync(errorBytes, 0, errorBytes.Length);
                    context.Response.Close();
                    return;
                }
                // Read request body
                string body;
                using (StreamReader reader = new StreamReader(context.Request.InputStream))
                {
                    body = await reader.ReadToEndAsync();
                }
                JObject payload = string.IsNullOrWhiteSpace(body) ? new JObject() : JObject.Parse(body);
                key = BuildKey(sn, cmd);
                Task timeout, completed;
                JObject deviceResponse;
                JToken enrollToken, tempToken;
                int enrollId, tempInt;
                byte[] responseBytes;
                TaskCompletionSource<JObject> tcs = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
                PagedCommandContext pagedCtx;
                if (!PendingCommands.TryAdd(key, tcs))
                {
                    context.Response.StatusCode = 409;
                    errorBytes = Encoding.UTF8.GetBytes($"unable to add command {key} to pending commands list on device {sn}.");
                    await context.Response.OutputStream.WriteAsync(errorBytes, 0, errorBytes.Length);
                    context.Response.Close();
                    return;
                }
                switch (cmd)
                {
                    case "getuserlist":
                        pagedCtx = new PagedCommandContext(tcs);
                        if (!RecognizedPagedCommands.TryAdd(key, pagedCtx)) throw new Exception($"Cmd({cmd}): paging context already exists");
                        WebSocketLoader.GetUserList(sn);
                        break;
                    case "getuserinfo":
                        if (!payload.TryGetValue("enrollid", out enrollToken) || !int.TryParse(enrollToken.ToString(), out enrollId))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid enrollid");
                        }
                        WebSocketLoader.GetUserInfo(sn, enrollId, 0);
                        break;
                    case "getallusers":
                        pagedCtx = new PagedCommandContext(tcs);
                        if (!RecognizedPagedCommands.TryAdd(key, pagedCtx)) throw new Exception($"Cmd({cmd}): paging context already exists");
                        WebSocketLoader.GetAllUsers(sn);
                        break;
                    case "setuserinfo":
                        {
                            SetUserInfoRequestDto dto;
                            try
                            {
                                dto = payload.ToObject<SetUserInfoRequestDto>();
                            }
                            catch
                            {
                                throw new Exception($"Cmd({cmd}): Invalid setuserinfo payload");
                            }
                            if (dto == null || dto.EnrollId <= 0 || string.IsNullOrEmpty(dto.Record)) throw new Exception($"Cmd({cmd}): Missing required setuserinfo fields");
                            // SDK REQUIRES this, even if meaningless
                            double reservedFpTime = 0d;
                            string fpdata;
                            // backupnum defines how record is interpreted
                            switch (dto.BackupNum)
                            {
                                case 0:
                                case 1:
                                case 2:
                                case 3:
                                case 4:
                                case 5:
                                case 6:
                                case 7:
                                case 8:
                                case 9: // Fingerprint
                                case 20:
                                case 21:
                                case 22:
                                case 23:
                                case 24:
                                case 25:
                                case 26:
                                case 27:// Face template
                                case 50:// AI face photo (base64)
                                    fpdata = dto.Record;
                                    break;
                                case 10: // Card
                                case 11: // Password
                                    fpdata = dto.Record; // SDK still wants string
                                    break;
                                default:
                                    throw new Exception($"Cmd({cmd}): Unsupported backupnum {dto.BackupNum}");
                            }

                            WebSocketLoader.SetUserInfo(
                                sn,
                                dto.EnrollId,
                                dto.Name ?? string.Empty,
                                dto.BackupNum,
                                dto.Admin,
                                reservedFpTime,
                                fpdata
                            );

                            break;
                        }
                    case "deleteuser":
                        if (!payload.TryGetValue("enrollid", out enrollToken) || !int.TryParse(enrollToken.ToString(), out enrollId))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid enrollid");
                        }
                        WebSocketLoader.DeleteUser(sn, enrollId, 13); //0~9 :fp  10 pwd ;11: card ;12: all fp ;13 :all(fp pwd card name)
                        break;
                    case "enableuser":
                    case "disableuser":
                        if (!payload.TryGetValue("enrollid", out enrollToken) || !int.TryParse(enrollToken.ToString(), out enrollId))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid enrollid");
                        }
                        WebSocketLoader.EnableUser(sn, enrollId, cmd == "enableuser"); //1 for enalbe the user
                        break;
                    case "cleanuser":
                        WebSocketLoader.CleanUser(sn);
                        break;
                    case "getusername":
                        if (!payload.TryGetValue("enrollid", out enrollToken) || !int.TryParse(enrollToken.ToString(), out enrollId))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid enrollid");
                        }
                        WebSocketLoader.GetUsername(sn, enrollId);
                        break;
                    case "setusername":
                        if (!payload.TryGetValue("enrollid", out enrollToken) || !int.TryParse(enrollToken.ToString(), out enrollId))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid enrollid");
                        }
                        if (!payload.TryGetValue("name", out tempToken))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid username");
                        }
                        WebSocketLoader.SetUsername(sn, enrollId, tempToken.ToString());
                        break;
                    case "getnewlog":
                        pagedCtx = new PagedCommandContext(tcs);
                        if (!RecognizedPagedCommands.TryAdd(key, pagedCtx)) throw new Exception($"Cmd({cmd}): paging context already exists");
                        WebSocketLoader.GetNewLog(sn);
                        break;
                    case "getalllog":
                        pagedCtx = new PagedCommandContext(tcs);
                        if (!RecognizedPagedCommands.TryAdd(key, pagedCtx)) throw new Exception($"Cmd({cmd}): paging context already exists");
                        WebSocketLoader.GetAllLog(sn);
                        break;
                    case "cleanlog":
                        WebSocketLoader.CleanLog(sn);
                        break;
                    case "initsys":
                        WebSocketLoader.InitSys(sn);
                        break;
                    case "reboot":
                        WebSocketLoader.Reboot(sn);
                        break;
                    case "cleanadmin":
                        WebSocketLoader.CleanAdmin(sn);
                        break;
                    case "settime":
                        if (!payload.TryGetValue("cloudtime", out tempToken)
                            || string.IsNullOrEmpty(tempToken.ToString())
                            || !DateTime.TryParseExact(tempToken.ToString(), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid date-time");
                        }
                        // time format expected: "yyyy-MM-dd HH:mm:ss"
                        WebSocketLoader.SetTime(sn, tempToken.ToString());
                        break;
                    case "gettime":
                        WebSocketLoader.GetTime(sn);
                        break;
                    case "setdevinfo":
                        int deviceid = 1;// Termial id
                        int language = 1;// Constants.Langs
                        int volume = 6; // 0~10 default:6
                        int screensaver = 1;// 0:no screensaver 1~255 :when inopration wait for 1~255 seconds and then go to screensaver.
                        int verifymode = 0;// Constants.VerifyMode
                        int sleep = 0;//0: no sleep; 1: sleep,and the fingerprint sensor will allway on
                        int userfpnum = 3;//how many fingerprints per user 1~10，default:3
                        int loghint = 1000;//when the logs will full less then 1000 ,and the terminal will hint;0:no hint
                        int reverifytime = 5;//reverify time 0~255 minute
                        if (payload.TryGetValue("deviceid", out tempToken)) _ = int.TryParse(tempToken.ToString(), out deviceid);
                        if (payload.TryGetValue("language", out tempToken)) _ = int.TryParse(tempToken.ToString(), out language);
                        if (payload.TryGetValue("volume", out tempToken)) _ = int.TryParse(tempToken.ToString(), out volume);
                        if (payload.TryGetValue("screensaver", out tempToken)) _ = int.TryParse(tempToken.ToString(), out screensaver);
                        if (payload.TryGetValue("verifymode", out tempToken)) _ = int.TryParse(tempToken.ToString(), out verifymode);
                        if (payload.TryGetValue("sleep", out tempToken)) _ = int.TryParse(tempToken.ToString(), out sleep);
                        if (payload.TryGetValue("userfpnum", out tempToken)) _ = int.TryParse(tempToken.ToString(), out userfpnum);
                        if (payload.TryGetValue("loghint", out tempToken)) _ = int.TryParse(tempToken.ToString(), out loghint);
                        if (payload.TryGetValue("reverifytime", out tempToken)) _ = int.TryParse(tempToken.ToString(), out reverifytime);
                        WebSocketLoader.SetdevInfo(sn, deviceid, language, volume, screensaver, verifymode, sleep, userfpnum, loghint, reverifytime);
                        break;
                    case "getdevinfo":
                        WebSocketLoader.GetDevInfo(sn);
                        break;
                    case "opendoor":
                        if (!payload.TryGetValue("doornum", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid doornum");
                        }
                        WebSocketLoader.OpenDoor(sn, tempInt);
                        break;
                    case "setdevlock":
                        {
                            SetDevLockRequestDto dto;
                            try
                            {
                                dto = payload.ToObject<SetDevLockRequestDto>();
                            }
                            catch
                            {
                                throw new Exception($"Cmd({cmd}): Invalid setdevlock payload");
                            }

                            if (dto == null)
                                throw new Exception($"Cmd({cmd}): Missing payload");

                            WebSocketLoader.SetDevLock(
                                sn,
                                dto.Enable ? 1 : 0,
                                dto.WeekZone,
                                dto.Group,
                                dto.UseHoliday ? 1 : 0,
                                dto.VerifyMode
                            );

                            break;
                        }
                    case "getdevlock":
                        WebSocketLoader.GetDevLock(sn);
                        break;
                    case "getuserlock":
                        if (!payload.TryGetValue("enrollid", out enrollToken) || !int.TryParse(enrollToken.ToString(), out enrollId))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid enrollid");
                        }
                        WebSocketLoader.GetUserLock(sn, enrollId);
                        break;
                    case "deleteuserlock":
                        if (!payload.TryGetValue("enrollid", out enrollToken) || !int.TryParse(enrollToken.ToString(), out enrollId))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid enrollid");
                        }
                        WebSocketLoader.DeleteUserLock(sn, enrollId);
                        break;
                    case "cleanuserlock":
                        WebSocketLoader.CleanUserLock(sn);
                        break;
                    case "disabledevice":
                        WebSocketLoader.DisableDevice(sn);
                        break;
                    case "enabledevice":
                        WebSocketLoader.EnableDevice(sn);
                        break;
                    case "getholiday":
                        if (!payload.TryGetValue("index", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid index");
                        }
                        WebSocketLoader.GetHoliday(sn, tempInt);
                        break;
                    case "setholiday":
                        if (!payload.TryGetValue("index", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                            throw new Exception($"Cmd({cmd}): Missing or invalid index");
                        int index = tempInt;
                        if (!payload.TryGetValue("year", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                            throw new Exception($"Cmd({cmd}): Missing or invalid year");
                        int year = tempInt;
                        if (!payload.TryGetValue("month", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                            throw new Exception($"Cmd({cmd}): Missing or invalid month");
                        int month = tempInt;
                        if (!payload.TryGetValue("day", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                            throw new Exception($"Cmd({cmd}): Missing or invalid day");
                        int day = tempInt;
                        if (!payload.TryGetValue("type", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                            throw new Exception($"Cmd({cmd}): Missing or invalid type");
                        int type = tempInt;
                        WebSocketLoader.SetHoliday(sn, index, year, month, day, type);
                        break;
                    case "deleteholiday":
                        if (!payload.TryGetValue("index", out tempToken) || !int.TryParse(tempToken.ToString(), out tempInt))
                        {
                            throw new Exception($"Cmd({cmd}): Missing or invalid index");
                        }
                        WebSocketLoader.DeleteHoliday(sn, tempInt);
                        break;
                    case "cleanholiday":
                        WebSocketLoader.CleanHoliday(sn);
                        break;
                    case "setuserlock":
                    default:
                        throw new Exception($"Command ({cmd}) not supported");
                }
                #region repeated code
                timeout = Task.Delay(TimeSpan.FromSeconds(30));
                completed = await Task.WhenAny(tcs.Task, timeout);
                if (completed == timeout)
                {
                    throw new TimeoutException();
                }
                deviceResponse = await tcs.Task;
                responseBytes = Encoding.UTF8.GetBytes(deviceResponse.ToString());
                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = responseBytes.Length;
                await context.Response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length);
                #endregion
            }
            catch (TimeoutException)
            {
                context.Response.StatusCode = 504;
                byte[] timeoutBytes = Encoding.UTF8.GetBytes("Device timeout.");
                await context.Response.OutputStream.WriteAsync(timeoutBytes, 0, timeoutBytes.Length);
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 500;
                byte[] exceptionBytes = Encoding.UTF8.GetBytes($"Device exception {ex.Message}.");
                await context.Response.OutputStream.WriteAsync(exceptionBytes, 0, exceptionBytes.Length);
            }
            finally
            {
                if (!string.IsNullOrEmpty(key)) Cleanup(key);
                context.Response.Close();
            }
        }
    }
}
