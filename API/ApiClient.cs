using BiometricService.API.DTOs;
using BiometricService.API.SkdDTOs;
using Newtonsoft.Json;
using System;
using System.Configuration;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace BiometricService.API
{
    public static class ApiClient
    {
        private static readonly HttpClient _client = new HttpClient
        {
            BaseAddress = new Uri(SettingsProvider.Get("MainApiBaseUri"))
        };
        public static void CallAPI(string cmd, string fullMsg)
        {
            if (string.IsNullOrEmpty(cmd) == false) 
            {
                switch (cmd)
                {
                    case "reg":
                        GenerateRegister_APICall(fullMsg);
                        break;
                    case "sendlog":
                        GenerateAttendance_APICall(fullMsg);
                        break;
                    case "senduser":
                        GenerateSendUser_APICall(fullMsg);
                        break;
                    default:
                        break;
                }
            }
        }

        private static string GetAPIName(string cmd)
        {
            switch (cmd)
            {
                case "reg":
                    return SettingsProvider.Get("Register_ApiName");
                case "sendlog":
                    return SettingsProvider.Get("Attendance_ApiName");
                case "senduser":
                    return SettingsProvider.Get("SendUser_ApiName");
                default:
                    return "";
            }
        }
        private static void GenerateRegister_APICall(string jsonMsg)
        {
            SdkRegDto sdkDto = JsonConvert.DeserializeObject<SdkRegDto>(jsonMsg);
            _ = Task.Run(() => SendAPICallAsync(sdkDto.sn, sdkDto.cmd, sdkDto));
        }
        private static void GenerateAttendance_APICall(string jsonMsg)
        {
            SendLogDto sdkDto = JsonConvert.DeserializeObject<SendLogDto>(jsonMsg);
            foreach (Record record in sdkDto.record)
            {
                AttendanceLogDto dto = new AttendanceLogDto
                {
                    EmployeeId = record.enrollid,
                    EventTime = DateTime.ParseExact(record.time, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                };
                _ = Task.Run(() => SendAPICallAsync(sdkDto.sn, sdkDto.cmd, dto));
            }
        }
        private static void GenerateSendUser_APICall(string fullMsg)
        {
            throw new NotImplementedException();
        }

        private static async Task SendAttendanceAsync(string sn, object dto)
        {
            try
            {
                string json = JsonConvert.SerializeObject(dto);
                StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await _client.PostAsync($"api/{ConfigurationManager.AppSettings["Attendance_ApiName"]}", content);
                response.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                LogHelper.Error(ex.Message, sn);
            }
        }

        private static async Task SendAPICallAsync<TDto>(string sn, string cmd, TDto dto)
        {
            try
            {
                string json = JsonConvert.SerializeObject(dto);
                using (StringContent content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    using (HttpResponseMessage response = await _client.PostAsync($"api/{GetAPIName(cmd)}", content))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            string body = await response.Content.ReadAsStringAsync();
                            LogHelper.Error($"API error ({response.StatusCode}): {body}", sn);
                        }
                        response.EnsureSuccessStatusCode();
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                LogHelper.Error($"HTTP error: {ex}", sn);
            }
            catch (Exception ex)
            {
                LogHelper.Error($"Unexpected error: {ex}", sn);
            }
        }
    }
}
