using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Life.Domain.Model;

namespace Life.Domain.Economy
{
    public sealed class CareerTrackDefinition
    {
        public string Id;
        public string DisplayName;
        public string MarketKey;
        public int MinAge;
        public int RequiredSkill;
        public int RequiredKnowledge;
        public long BaseQuarterSalaryVnd;
        public long LevelBonusVnd;
        public string Description;
    }

    public sealed class EducationPathDefinition
    {
        public string Id;
        public string DisplayName;
        public int MinAge;
        public long TuitionPerQuarterVnd;
        public int MinKnowledgeForScholarship;
        public string Description;
    }

    public static class CareerEducationCatalog
    {
        public static readonly CareerTrackDefinition[] Careers = new CareerTrackDefinition[]
        {
            new CareerTrackDefinition { Id = "technology", DisplayName = "Công nghệ & Phần mềm", MarketKey = "technology", MinAge = 18, RequiredSkill = 30, RequiredKnowledge = 40, BaseQuarterSalaryVnd = 12000000L, LevelBonusVnd = 4500000L, Description = "Phát triển ứng dụng, dữ liệu và công cụ số." },
            new CareerTrackDefinition { Id = "education", DisplayName = "Giáo dục & Đào tạo", MarketKey = "education", MinAge = 18, RequiredSkill = 25, RequiredKnowledge = 45, BaseQuarterSalaryVnd = 9500000L, LevelBonusVnd = 3000000L, Description = "Giảng dạy, cố vấn học tập và xây dựng tài liệu." },
            new CareerTrackDefinition { Id = "creative", DisplayName = "Thiết kế & Sáng tạo", MarketKey = "creative", MinAge = 18, RequiredSkill = 25, RequiredKnowledge = 30, BaseQuarterSalaryVnd = 10500000L, LevelBonusVnd = 3800000L, Description = "Minh họa, thiết kế không gian và sản phẩm văn hóa." },
            new CareerTrackDefinition { Id = "service", DisplayName = "Dịch vụ & Vận hành", MarketKey = "community", MinAge = 18, RequiredSkill = 15, RequiredKnowledge = 20, BaseQuarterSalaryVnd = 8000000L, LevelBonusVnd = 2200000L, Description = "Quản lý cửa hàng, chăm sóc khách hàng và điều phối." },
            new CareerTrackDefinition { Id = "engineering", DisplayName = "Kỹ thuật & Hạ tầng xanh", MarketKey = "technology", MinAge = 18, RequiredSkill = 35, RequiredKnowledge = 45, BaseQuarterSalaryVnd = 12500000L, LevelBonusVnd = 4200000L, Description = "Năng lượng sạch, cơ điện và công trình bền vững." },
            new CareerTrackDefinition { Id = "research", DisplayName = "Nghiên cứu & Khoa học", MarketKey = "education", MinAge = 20, RequiredSkill = 35, RequiredKnowledge = 55, BaseQuarterSalaryVnd = 11500000L, LevelBonusVnd = 4000000L, Description = "Nghiên cứu ứng dụng và phân tích hệ thống." },
            new CareerTrackDefinition { Id = "community", DisplayName = "Phát triển Cộng đồng", MarketKey = "community", MinAge = 18, RequiredSkill = 20, RequiredKnowledge = 30, BaseQuarterSalaryVnd = 9000000L, LevelBonusVnd = 2800000L, Description = "Tổ chức dự án xã hội, thư viện và môi trường xanh." },
            new CareerTrackDefinition { Id = "business", DisplayName = "Kinh doanh & Dự án nhỏ", MarketKey = "creative", MinAge = 18, RequiredSkill = 30, RequiredKnowledge = 35, BaseQuarterSalaryVnd = 11000000L, LevelBonusVnd = 5000000L, Description = "Lập kế hoạch tài chính, vận hành xưởng và khởi nghiệp." }
        };

        public static readonly EducationPathDefinition[] EducationPaths = new EducationPathDefinition[]
        {
            new EducationPathDefinition { Id = "university", DisplayName = "Đại học chính quy", MinAge = 18, TuitionPerQuarterVnd = 2500000L, MinKnowledgeForScholarship = 60, Description = "Đào tạo chuyên sâu, mở rộng cơ hội nghiên cứu & công nghệ." },
            new EducationPathDefinition { Id = "vocational", DisplayName = "Đào tạo nghề thực hành", MinAge = 16, TuitionPerQuarterVnd = 1200000L, MinKnowledgeForScholarship = 50, Description = "Tập trung kỹ năng nghề thực tế, nhanh chóng đi làm." },
            new EducationPathDefinition { Id = "self_study", DisplayName = "Tự học & Khám phá dự án", MinAge = 15, TuitionPerQuarterVnd = 200000L, MinKnowledgeForScholarship = 999, Description = "Linh hoạt theo đuổi sở thích, tự xây hồ sơ thành tích." },
            new EducationPathDefinition { Id = "continuing_ed", DisplayName = "Chuyển hướng / Học bổ sung", MinAge = 22, TuitionPerQuarterVnd = 1500000L, MinKnowledgeForScholarship = 65, Description = "Quay lại học để chuyển ngành nghề ở bất kỳ giai đoạn nào." }
        };

        public static CareerTrackDefinition FindCareer(string id)
        {
            for (int i = 0; i < Careers.Length; i++)
            {
                if (string.Equals(Careers[i].Id, id, StringComparison.Ordinal)) return Careers[i];
            }
            return null;
        }

        public static EducationPathDefinition FindEducation(string id)
        {
            for (int i = 0; i < EducationPaths.Length; i++)
            {
                if (string.Equals(EducationPaths[i].Id, id, StringComparison.Ordinal)) return EducationPaths[i];
            }
            return null;
        }

        public static string GetEducationLabelVi(string status)
        {
            switch (status)
            {
                case "elementary": return "Tiểu học";
                case "secondary": return "Trung học phổ thông";
                case "university": return "Đang học Đại học";
                case "vocational": return "Đang học nghề";
                case "self_study": return "Tự học khám phá";
                case "continuing_ed": return "Học chuyển hướng";
                case "graduate": return "Đã hoàn thành đào tạo";
                default: return status ?? "Học tập suốt đời";
            }
        }

        public static string GetCareerLabelVi(string careerId, int level)
        {
            CareerTrackDefinition c = FindCareer(careerId);
            if (c == null) return "Chưa đi làm chính thức";
            string rank = level <= 1 ? "Mới vào nghề" : (level == 2 ? "Chuyên viên" : (level == 3 ? "Trưởng nhóm" : "Cố vấn cấp cao"));
            return c.DisplayName + " (" + rank + " • Cấp " + level + ")";
        }
    }

    /// <summary>
    /// Builds an authentic offline Vietnamese life biography from actual simulation records (GDD Section 4.7).
    /// </summary>
    public static class LifeBiographyBuilder
    {
        public static string BuildBiography(GameState state)
        {
            if (state == null || state.Player == null) return string.Empty;
            PlayerState p = state.Player;
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("TIỂU SỬ CUỘC ĐỜI — " + p.Name.ToUpperInvariant());
            sb.AppendLine("Quê hương giả lập: " + state.World.RegionName + " • Seed #" + state.Seed);
            sb.AppendLine("Tuổi hiện tại: " + p.AgeYears + " tuổi (" + AgeHelper.GetStageLabelVi(AgeHelper.GetStage(p.AgeQuarters)) + ") • Năm " + state.World.CalendarYear);
            sb.AppendLine();

            sb.AppendLine("1. Hành trình học vấn & sự nghiệp");
            sb.AppendLine("• Học vấn: " + CareerEducationCatalog.GetEducationLabelVi(p.EducationStatus));
            sb.AppendLine("• Nghề nghiệp: " + CareerEducationCatalog.GetCareerLabelVi(p.CareerId, p.CareerLevel));
            sb.AppendLine("• Mục tiêu theo đuổi: " + p.CurrentGoal);
            sb.AppendLine("• Tài sản ảo: " + p.NetWorthVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫ (Tiền mặt: " + p.CashVnd.ToString("N0", CultureInfo.InvariantCulture) + " ₫)");
            sb.AppendLine();

            // Top 3 memorable relationships
            sb.AppendLine("2. Những mối quan hệ đáng nhớ");
            List<NpcState> ranked = new List<NpcState>(state.Npcs);
            ranked.Sort(delegate(NpcState a, NpcState b)
            {
                RelationshipEdge ea = state.FindRelationship(p.Id, a.Id);
                RelationshipEdge eb = state.FindRelationship(p.Id, b.Id);
                int sa = ea != null ? (ea.Closeness + ea.Trust) : 0;
                int sbVal = eb != null ? (eb.Closeness + eb.Trust) : 0;
                int cmp = sbVal.CompareTo(sa);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
            });
            int relCount = Math.Min(4, ranked.Count);
            for (int i = 0; i < relCount; i++)
            {
                NpcState npc = ranked[i];
                RelationshipEdge e = state.FindRelationship(p.Id, npc.Id);
                sb.AppendLine("• " + npc.Name + " (" + npc.Occupation + ") — Thân thiết " + (e != null ? e.Closeness : 0) + ", Tin tưởng " + (e != null ? e.Trust : 0));
            }
            sb.AppendLine();

            sb.AppendLine("3. Dấu ấn Hiệu ứng Cánh Bướm & Cột mốc");
            sb.AppendLine("• Tổng sự kiện đã trải qua: " + state.Occurrences.Count + " • Ký ức lưu giữ: " + state.Memories.Count + " • Chuỗi nhân quả: " + state.CausalEdges.Count);
            if (p.Achievements.Count > 0)
            {
                sb.AppendLine("• Thành tựu đạt được: " + string.Join(", ", p.Achievements.ToArray()));
            }
            int shownMilestones = 0;
            for (int i = 0; i < state.Journal.Count && shownMilestones < 6; i++)
            {
                JournalEntry j = state.Journal[i];
                if (j.Category == "milestone" || j.Category == "butterfly" || j.Category == "career")
                {
                    sb.AppendLine("  - [Tuổi " + j.AgeYears + "] " + j.Title + ": " + j.Summary);
                    shownMilestones++;
                }
            }

            return sb.ToString().TrimEnd();
        }
    }
}
