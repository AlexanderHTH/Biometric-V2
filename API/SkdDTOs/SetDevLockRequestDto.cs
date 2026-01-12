using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiometricService.API.SkdDTOs
{
    public class SetDevLockRequestDto
    {
        /// <summary>
        /// Enable or disable device lock
        /// </summary>
        public bool Enable { get; set; }

        /// <summary>
        /// Week zone index (0–7 depending on device)
        /// </summary>
        public int WeekZone { get; set; } = 0;

        /// <summary>
        /// Time group index
        /// </summary>
        public int Group { get; set; } = 0;

        /// <summary>
        /// Whether holidays are respected
        /// </summary>
        public bool UseHoliday { get; set; } = false;

        /// <summary>
        /// Verification mode (vendor enum)
        /// </summary>
        public int VerifyMode { get; set; } = 0;
    }
}
