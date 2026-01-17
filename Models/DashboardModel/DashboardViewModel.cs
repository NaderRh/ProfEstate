using BLL.DTOs.DashboardDTO;

namespace ProfEstate.Models.DashboardModel
{
    public class DashboardViewModel
    {
        // 1. البيانات الأساسية القادمة من الـ Service
        public DashboardDataDTO Data { get; set; }

        // 2. خصائص العرض (UI Helpers)
        public string UserName { get; set; } // لعرض اسم المستخدم
        public string UserRole { get; set; } // لعرض الرتبة (مدير، موظف...)

        // رسالة ترحيب ديناميكية بناءً على الوقت
        public string GreetingMessage
        {
            get
            {
                var hour = DateTime.Now.Hour;
                if (hour < 12) return "صباح الخير";
                if (hour < 17) return "طاب مساؤك";
                return "مساء الخير";
            }
        }

        // خاصية لحساب نسبة الإنجاز المالي (للـ Progress Bars)
        public int CollectionPercentage
        {
            get
            {
                if (Data == null || Data.TotalExpectedRevenue == 0) return 0;
                return (int)((Data.CollectedRevenue / Data.TotalExpectedRevenue) * 100);
            }
        }

        // خاصية لحساب نسبة الإشغال (للـ Progress Bars)
        public int OccupancyPercentage
        {
            get
            {
                if (Data == null || Data.TotalUnits == 0) return 0;
                return (int)(((decimal)Data.OccupiedUnits / Data.TotalUnits) * 100);
            }
        }
    }
}