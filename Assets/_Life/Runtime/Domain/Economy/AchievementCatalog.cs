using System;
using System.Collections.Generic;
using Life.Domain.Model;

namespace Life.Domain.Economy
{
    public sealed class AchievementDefinition
    {
        public string Id;
        public string Title;
        public string Description;
        public string Category;
    }

    /// <summary>
    /// Pure C# evaluator for 16 meaningful life achievements (GDD Section 6.3 / M5).
    /// Zero UnityEngine dependency, idempotent evaluation.
    /// </summary>
    public static class AchievementCatalog
    {
        public static readonly List<AchievementDefinition> All = new List<AchievementDefinition>
        {
            new AchievementDefinition { Id = "first_steps", Title = "Bước chân đầu tiên", Description = "Trải qua năm đầu tiên tại Phường Nắng Mới.", Category = "Hành trình" },
            new AchievementDefinition { Id = "scholar_mind", Title = "Tâm hồn hiếu học", Description = "Đạt Tri thức từ 70 trở lên.", Category = "Học tập" },
            new AchievementDefinition { Id = "creative_spark", Title = "Ngọn lửa sáng tạo", Description = "Đạt Sáng tạo từ 70 trở lên.", Category = "Sáng tạo" },
            new AchievementDefinition { Id = "heart_of_neighborhood", Title = "Trái tim khu phố", Description = "Đạt Giao tiếp từ 70 và Gắn kết từ 65.", Category = "Cộng đồng" },
            new AchievementDefinition { Id = "trusted_friend", Title = "Người bạn đáng tin", Description = "Xây dựng quan hệ đạt Độ tin tưởng >= 75 với một cư dân.", Category = "Quan hệ" },
            new AchievementDefinition { Id = "wide_circle", Title = "Vòng tròn kết nối", Description = "Có ít nhất 4 mối quan hệ thân thiết (>= 55).", Category = "Quan hệ" },
            new AchievementDefinition { Id = "first_career", Title = "Khởi đầu sự nghiệp", Description = "Trúng tuyển công việc chính thức đầu tiên.", Category = "Sự nghiệp" },
            new AchievementDefinition { Id = "career_master", Title = "Chuyên gia vững vàng", Description = "Đạt cấp độ nghề nghiệp từ 3 trở lên.", Category = "Sự nghiệp" },
            new AchievementDefinition { Id = "financial_cushion", Title = "Quỹ dự phòng vững chắc", Description = "Tích lũy tổng tài sản ròng đạt 10,000,000 ₫.", Category = "Tài chính" },
            new AchievementDefinition { Id = "cozy_collector", Title = "Góc sống tiện nghi", Description = "Sở hữu ít nhất 3 vật phẩm từ Cửa hàng.", Category = "Lối sống" },
            new AchievementDefinition { Id = "project_creator", Title = "Người kiến tạo", Description = "Hoàn thành ít nhất 1 dự án cá nhân nhiều quý.", Category = "Dự án" },
            new AchievementDefinition { Id = "butterfly_witness", Title = "Chứng nhân Cánh Bướm", Description = "Chứng kiến ít nhất 2 chuỗi sự kiện nhân-quả liên kết.", Category = "Cánh Bướm" },
            new AchievementDefinition { Id = "healthy_balance", Title = "Sống khỏe & cân bằng", Description = "Cùng lúc giữ Sức khỏe >= 75 và Tâm trạng >= 75 sau tuổi 25.", Category = "Cân bằng" },
            new AchievementDefinition { Id = "trusted_mentor", Title = "Người truyền lửa", Description = "Hoàn thành dự án cố vấn hoặc đạt Uy tín >= 75.", Category = "Cố vấn" },
            new AchievementDefinition { Id = "golden_years", Title = "Mùa vàng bình an", Description = "Bước vào giai đoạn Về sau (61+ tuổi) với nhiều ký ức đẹp.", Category = "Hành trình" },
            new AchievementDefinition { Id = "full_life_story", Title = "Một đời trọn vẹn", Description = "Đi trọn hành trình đến mốc tổng kết tuổi 80.", Category = "Hành trình" }
        };

        public static AchievementDefinition Find(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.Ordinal)) return All[i];
            }
            return null;
        }

        public static void EvaluateAll(GameState state, List<string> summaries)
        {
            if (state == null || state.Player == null) return;
            PlayerState p = state.Player;

            if (state.World.CurrentTick >= 4) Grant(state, "first_steps", summaries);
            if (p.GetStat(StatNames.Knowledge) >= 70) Grant(state, "scholar_mind", summaries);
            if (p.GetStat(StatNames.Creativity) >= 70) Grant(state, "creative_spark", summaries);
            if (p.GetStat(StatNames.Social) >= 70 && p.GetStat(StatNames.Belonging) >= 65) Grant(state, "heart_of_neighborhood", summaries);
            if (p.CareerLevel >= 1) Grant(state, "first_career", summaries);
            if (p.CareerLevel >= 3) Grant(state, "career_master", summaries);
            if (p.NetWorthVnd >= 10000000L) Grant(state, "financial_cushion", summaries);
            if (p.GetStat(StatNames.Reputation) >= 75) Grant(state, "trusted_mentor", summaries);
            if (p.AgeYears >= 25 && p.GetStat(StatNames.Health) >= 75 && p.GetStat(StatNames.Mood) >= 75) Grant(state, "healthy_balance", summaries);
            if (p.AgeYears >= 61) Grant(state, "golden_years", summaries);
            if (state.IsLifeCompleted || p.AgeYears >= AgeHelper.SummaryAgeYears) Grant(state, "full_life_story", summaries);

            // Count close/trusted bonds
            int closeCount = 0;
            bool hasHighTrust = false;
            for (int i = 0; i < state.Relationships.Count; i++)
            {
                RelationshipEdge r = state.Relationships[i];
                if (!string.Equals(r.SourceId, p.Id, StringComparison.Ordinal)) continue;
                if (r.Trust >= 75) hasHighTrust = true;
                if (r.Closeness >= 55) closeCount++;
            }
            if (hasHighTrust) Grant(state, "trusted_friend", summaries);
            if (closeCount >= 4) Grant(state, "wide_circle", summaries);

            // Count owned shop items
            int ownedCount = 0;
            for (int i = 0; i < p.Flags.Count; i++)
            {
                if (p.Flags[i].StartsWith("owned_", StringComparison.Ordinal)) ownedCount++;
            }
            if (ownedCount >= 3) Grant(state, "cozy_collector", summaries);

            // Completed projects
            for (int i = 0; i < p.Projects.Count; i++)
            {
                if (p.Projects[i].IsCompleted)
                {
                    Grant(state, "project_creator", summaries);
                    break;
                }
            }

            // Butterfly causal chains
            if (state.CausalEdges.Count >= 2) Grant(state, "butterfly_witness", summaries);
        }

        private static void Grant(GameState state, string achievementId, List<string> summaries)
        {
            if (state.Player.Achievements.Contains(achievementId)) return;
            state.Player.Achievements.Add(achievementId);
            state.Player.Achievements.Sort(StringComparer.Ordinal);
            AchievementDefinition def = Find(achievementId);
            string title = def != null ? def.Title : achievementId;
            if (summaries != null)
            {
                summaries.Add("Mở thành tựu: " + title);
            }
        }
    }
}
