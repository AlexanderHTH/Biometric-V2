using System;

namespace BiometricService.API.DTOs
{
    public class AttendanceLogDto
    {
        public int EmployeeId { get; set; }
        public DateTime EventTime { get; set; }
    }
}
