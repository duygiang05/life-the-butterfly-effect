using System;
using System.Collections.Generic;
using Life.Domain.Model;

namespace Life.Domain.Economy
{
    public sealed class ShopItemDefinition
    {
        public string Id;
        public string Name;
        public string Category;
        public long PriceVnd;
        public string Description;
        public string PrimaryStat;
        public int PrimaryDelta;
        public string SecondaryStat;
        public int SecondaryDelta;
    }

    public sealed class PersonalProjectDefinition
    {
        public string Id;
        public string Title;
        public string Category;
        public string Description;
        public int MinAge;
        public int TotalSteps;
        public int ApPerStep;
        public long StartCostVnd;
        public long RewardVnd;
        public string RewardStat1;
        public int RewardDelta1;
        public string RewardStat2;
        public int RewardDelta2;
        public string RewardAchievementId;
    }

    /// <summary>
    /// Pure C# catalog of 12 virtual lifestyle shop items and 6 multi-quarter personal projects
    /// (GDD Section 6.3 / M4 & M5). Zero UnityEngine dependency, C# 5 compatible.
    /// </summary>
    public static class ShopAndProjectsCatalog
    {
        public static readonly List<ShopItemDefinition> ShopItems = new List<ShopItemDefinition>
        {
            new ShopItemDefinition
            {
                Id = "item_notebook_set", Name = "Bộ sổ tay & bút vẽ", Category = "Học tập",
                PriceVnd = 80000L, Description = "Ghi chép ý tưởng mỗi ngày và phác thảo góc phố.",
                PrimaryStat = StatNames.Creativity, PrimaryDelta = 4, SecondaryStat = StatNames.Knowledge, SecondaryDelta = 3
            },
            new ShopItemDefinition
            {
                Id = "item_study_lamp", Name = "Đèn bàn bảo vệ mắt", Category = "Học tập",
                PriceVnd = 220000L, Description = "Ánh sáng ấm dịu giúp học buổi tối đỡ mỏi mắt.",
                PrimaryStat = StatNames.Knowledge, PrimaryDelta = 5, SecondaryStat = StatNames.Energy, SecondaryDelta = 4
            },
            new ShopItemDefinition
            {
                Id = "item_bicycle", Name = "Xe đạp thể thao khu phố", Category = "Sức khỏe",
                PriceVnd = 450000L, Description = "Đạp xe quanh công viên mỗi sáng để rèn sức bền.",
                PrimaryStat = StatNames.Health, PrimaryDelta = 6, SecondaryStat = StatNames.Mood, SecondaryDelta = 4
            },
            new ShopItemDefinition
            {
                Id = "item_home_garden", Name = "Vườn ban công mini", Category = "Nhà ở",
                PriceVnd = 600000L, Description = "Góc cây xanh mát mắt giúp thư giãn sau giờ làm.",
                PrimaryStat = StatNames.Mood, PrimaryDelta = 7, SecondaryStat = StatNames.Health, SecondaryDelta = 5
            },
            new ShopItemDefinition
            {
                Id = "item_acoustic_guitar", Name = "Đàn guitar gỗ mộc", Category = "Sở thích",
                PriceVnd = 750000L, Description = "Tự tập những bản nhạc dịu êm chia sẻ cùng bạn bè.",
                PrimaryStat = StatNames.Creativity, PrimaryDelta = 8, SecondaryStat = StatNames.Mood, SecondaryDelta = 5
            },
            new ShopItemDefinition
            {
                Id = "item_coffee_corner", Name = "Góc pha cà phê ấm cúng", Category = "Nhà ở",
                PriceVnd = 950000L, Description = "Mời bạn bè và hàng xóm ghé chơi trò chuyện cuối tuần.",
                PrimaryStat = StatNames.Social, PrimaryDelta = 6, SecondaryStat = StatNames.Belonging, SecondaryDelta = 6
            },
            new ShopItemDefinition
            {
                Id = "item_smartwatch", Name = "Đồng hồ theo dõi sức khỏe", Category = "Sức khỏe",
                PriceVnd = 1200000L, Description = "Nhắc nhở vận động đều đặn và giữ kỷ luật mỗi ngày.",
                PrimaryStat = StatNames.Health, PrimaryDelta = 8, SecondaryStat = StatNames.Persistence, SecondaryDelta = 5
            },
            new ShopItemDefinition
            {
                Id = "item_bookshelf_deluxe", Name = "Tủ sách tri thức gia đình", Category = "Nhà ở",
                PriceVnd = 1600000L, Description = "Kho tàng sách hay mở rộng tầm nhìn qua nhiều thế hệ.",
                PrimaryStat = StatNames.Knowledge, PrimaryDelta = 9, SecondaryStat = StatNames.Belonging, SecondaryDelta = 5
            },
            new ShopItemDefinition
            {
                Id = "item_studio_tablet", Name = "Bảng vẽ thiết kế số", Category = "Sáng tạo",
                PriceVnd = 2400000L, Description = "Công cụ tuyệt vời cho thiết kế, minh họa và sáng tạo nội dung.",
                PrimaryStat = StatNames.Creativity, PrimaryDelta = 10, SecondaryStat = StatNames.CareerSkill, SecondaryDelta = 7
            },
            new ShopItemDefinition
            {
                Id = "item_camera_kit", Name = "Máy ảnh du lịch nhỏ gọn", Category = "Sở thích",
                PriceVnd = 2800000L, Description = "Lưu giữ khoảnh khắc đáng nhớ của Phường Nắng Mới.",
                PrimaryStat = StatNames.Creativity, PrimaryDelta = 9, SecondaryStat = StatNames.Social, SecondaryDelta = 5
            },
            new ShopItemDefinition
            {
                Id = "item_coding_laptop", Name = "Máy tính xách tay học tập", Category = "Công việc",
                PriceVnd = 3500000L, Description = "Nâng cấp năng suất học tập, lập trình và dự án cá nhân.",
                PrimaryStat = StatNames.CareerSkill, PrimaryDelta = 10, SecondaryStat = StatNames.Knowledge, SecondaryDelta = 6
            },
            new ShopItemDefinition
            {
                Id = "item_eco_scooter", Name = "Xe máy điện xanh", Category = "Di chuyển",
                PriceVnd = 8500000L, Description = "Di chuyển êm ái, tiết kiệm năng lượng và thân thiện môi trường.",
                PrimaryStat = StatNames.Energy, PrimaryDelta = 8, SecondaryStat = StatNames.Reputation, SecondaryDelta = 8
            }
        };

        public static readonly List<PersonalProjectDefinition> Projects = new List<PersonalProjectDefinition>
        {
            new PersonalProjectDefinition
            {
                Id = "proj_zine", Title = "Tạp chí nhỏ Khu phố", Category = "Sáng tạo",
                Description = "Thu thập chuyện hay của hàng xóm và in ấn số tạp chí thủ công (3 bước).",
                MinAge = 10, TotalSteps = 3, ApPerStep = 1, StartCostVnd = 100000L, RewardVnd = 450000L,
                RewardStat1 = StatNames.Creativity, RewardDelta1 = 8,
                RewardStat2 = StatNames.Social, RewardDelta2 = 8,
                RewardAchievementId = "project_creator"
            },
            new PersonalProjectDefinition
            {
                Id = "proj_garden", Title = "Vườn Cộng đồng Xanh", Category = "Cộng đồng",
                Description = "Cải tạo khoảng đất trống thành vườn rau và hoa cho mọi người (3 bước).",
                MinAge = 12, TotalSteps = 3, ApPerStep = 1, StartCostVnd = 150000L, RewardVnd = 350000L,
                RewardStat1 = StatNames.Belonging, RewardDelta1 = 10,
                RewardStat2 = StatNames.Health, RewardDelta2 = 8,
                RewardAchievementId = "community_builder"
            },
            new PersonalProjectDefinition
            {
                Id = "proj_short_film", Title = "Phim ngắn Phố Nắng Mới", Category = "Nghệ thuật",
                Description = "Quay dựng bộ phim tài liệu ấm áp về những con người bình dị (4 bước).",
                MinAge = 16, TotalSteps = 4, ApPerStep = 1, StartCostVnd = 400000L, RewardVnd = 1800000L,
                RewardStat1 = StatNames.Creativity, RewardDelta1 = 14,
                RewardStat2 = StatNames.Reputation, RewardDelta2 = 10,
                RewardAchievementId = "storyteller_award"
            },
            new PersonalProjectDefinition
            {
                Id = "proj_indie_app", Title = "Ứng dụng Học tập Mở", Category = "Công nghệ",
                Description = "Thiết kế và ra mắt ứng dụng tự học miễn phí cho học sinh trong phường (4 bước).",
                MinAge = 16, TotalSteps = 4, ApPerStep = 1, StartCostVnd = 500000L, RewardVnd = 2800000L,
                RewardStat1 = StatNames.CareerSkill, RewardDelta1 = 12,
                RewardStat2 = StatNames.Knowledge, RewardDelta2 = 10,
                RewardAchievementId = "indie_maker"
            },
            new PersonalProjectDefinition
            {
                Id = "proj_mentor_club", Title = "Câu lạc bộ Cố vấn Trẻ", Category = "Cố vấn",
                Description = "Kết nối thế hệ đi trước với các bạn trẻ mới vào nghề (3 bước).",
                MinAge = 22, TotalSteps = 3, ApPerStep = 1, StartCostVnd = 300000L, RewardVnd = 1200000L,
                RewardStat1 = StatNames.Reputation, RewardDelta1 = 12,
                RewardStat2 = StatNames.Belonging, RewardDelta2 = 12,
                RewardAchievementId = "trusted_mentor"
            },
            new PersonalProjectDefinition
            {
                Id = "proj_memoir_book", Title = "Cuốn Hồi ký & Triển lãm", Category = "Di sản",
                Description = "Tổng hợp những ngã rẽ cuộc đời thành cuốn sách truyền cảm hứng (4 bước).",
                MinAge = 45, TotalSteps = 4, ApPerStep = 1, StartCostVnd = 600000L, RewardVnd = 2500000L,
                RewardStat1 = StatNames.Mood, RewardDelta1 = 15,
                RewardStat2 = StatNames.Belonging, RewardDelta2 = 15,
                RewardAchievementId = "life_legacy"
            }
        };

        public static ShopItemDefinition FindItem(string itemId)
        {
            for (int i = 0; i < ShopItems.Count; i++)
            {
                if (string.Equals(ShopItems[i].Id, itemId, StringComparison.Ordinal)) return ShopItems[i];
            }
            return null;
        }

        public static PersonalProjectDefinition FindProject(string projectId)
        {
            for (int i = 0; i < Projects.Count; i++)
            {
                if (string.Equals(Projects[i].Id, projectId, StringComparison.Ordinal)) return Projects[i];
            }
            return null;
        }
    }
}
