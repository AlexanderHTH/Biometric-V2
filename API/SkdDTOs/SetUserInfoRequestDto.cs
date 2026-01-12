using Newtonsoft.Json;

namespace BiometricService.API.SkdDTOs
{
    public class SetUserInfoRequestDto
    {
        [JsonProperty("enrollid")]
        public int EnrollId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("backupnum")]
        public int BackupNum { get; set; }

        [JsonProperty("admin")]
        public int Admin { get; set; }

        // record can be string OR number → keep as string
        [JsonProperty("record")]
        public string Record { get; set; }
    }
}
