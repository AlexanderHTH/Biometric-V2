using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BiometricService.Helpers
{
    internal class PagedCommandContext
    {
        public TaskCompletionSource<JObject> Tcs { get; }
        public List<JObject> Records { get; }
        public int ExpectedCount { get; set; } = -1;

        public PagedCommandContext(TaskCompletionSource<JObject> tcs)
        {
            Tcs = tcs;
        }
    }
}
