#!/usr/bin/env python3
"""
Authors the 70 handcrafted Vietnamese M2 event templates matching GDD Section 6.4:
- 15 Childhood & School (tuổi thơ & trường học)
- 10 Education & Skills (giáo dục & kỹ năng)
- 12 Career & Projects (nghề nghiệp & dự án)
- 12 Relationships & Family (quan hệ & gia đình)
-  8 Finance & Living (tài chính & sinh hoạt)
-  8 Hobby & Community (sở thích & cộng đồng)
-  5 World, Stage Transitions & Later Life (thế giới, chuyển giai đoạn, về sau)
Total: 70 unique event templates with multi-quarter & multi-year Butterfly Effect chains.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_PATH = os.path.join(ROOT, "Assets", "StreamingAssets", "LifeCatalog", "events.json")


def ev(eid, cat, min_age, max_age, title, desc, choices, weight=15, cd=8, max_occ=2,
       prio="normal", mandatory=True, actors=None, cond=None, tags=None):
    obj = {
        "id": eid,
        "schemaVersion": 1,
        "category": cat,
        "minAge": min_age,
        "maxAge": max_age,
        "baseWeight": weight,
        "cooldownTicks": cd,
        "maxOccurrences": max_occ,
        "priority": prio,
        "isMandatory": mandatory,
        "title": title,
        "description": desc,
        "choices": choices,
        "tags": tags or [cat]
    }
    if actors:
        obj["actors"] = actors
    if cond:
        obj["conditions"] = cond
    return obj


def ch(cid, label, effects, requires=None, reason=None):
    c = {"id": cid, "label": label, "effects": effects}
    if requires:
        c["requires"] = requires
        c["unavailableReason"] = reason or "Chưa đủ điều kiện."
    return c


def sd(stat, delta):
    return {"type": "statDelta", "stat": stat, "delta": delta}


def md(amount, text):
    return {"type": "moneyDelta", "amountVnd": amount, "text": text}


def rd(target, field, delta):
    return {"type": "relationshipDelta", "target": target, "field": field, "delta": delta}


def mem(tag, target=None, valence=60, importance=60):
    m = {"type": "addMemory", "tag": tag, "valence": valence, "importance": importance}
    if target:
        m["target"] = target
    return m


def flag(key):
    return {"type": "addFlag", "key": key}


def build_all_70_events():
    events = []

    # =========================================================================
    # GROUP 1: CHILDHOOD & SCHOOL (15 events)
    # =========================================================================
    # 1. Signature M1/M2 Butterfly Seed (preserved exact ID for golden tests!)
    events.append(ev(
        "education.help_friend.v1", "education", 6, 22,
        "Người bạn cần ôn bài cùng",
        "{{friend.name}} đang gặp khó khăn trước buổi kiểm tra sắp tới và hỏi xem {{player.name}} có thể cùng ôn tập chiều nay không.",
        [
            ch("help", "Dành thời gian ôn bài cùng {{friend.name}}", [
                sd("knowledge", 3), sd("energy", -8),
                rd("friend", "trust", 8), rd("friend", "closeness", 6),
                mem("helped_friend_study", "friend", 80, 85),
                flag("helped_friend_study_done"),
                {
                    "type": "scheduleEffect", "delayTicks": 2, "expiryTicks": 16,
                    "requiredMemoryTag": "helped_friend_study", "minRelationshipTrust": 40,
                    "effect": {
                        "type": "addFlag", "key": "study_partner_followup", "target": "friend",
                        "text": "Nhờ buổi ôn bài cùng nhau trước đây, {{friend.name}} nhớ tới bạn khi lên ý tưởng cho một dự án nhỏ."
                    }
                }
            ]),
            ch("share_notes", "Gửi vở ghi chép và chúc bạn làm bài tốt", [
                rd("friend", "trust", 3), mem("shared_study_notes", "friend", 40, 45)
            ]),
            ch("later", "Hẹn dịp khác vì muốn giữ sức", [
                sd("energy", 5), mem("study_help_postponed", "friend", -10, 30)
            ])
        ],
        weight=35, cd=8, max_occ=2, prio="high",
        actors=[{"slot": "friend", "relationship": "friend", "role": "friend"}],
        cond={"all": [{"type": "hasActor", "slot": "friend"}, {"type": "notHasFlag", "key": "helped_friend_study_done"}]},
        tags=["friendship", "study", "butterfly_seed"]
    ))

    # 2. Signature Butterfly Payoff (preserved exact ID for golden tests!)
    events.append(ev(
        "butterfly.study_followup.v1", "opportunity", 6, 35,
        "Lời mời từ ký ức cũ",
        "Còn nhớ buổi ôn bài trước đây? {{friend.name}} đạt kết quả rất tốt và nay muốn rủ {{player.name}} cùng tham gia cuộc thi sáng tạo của khu phố!",
        [
            ch("join_team", "Nhận lời lập đội thi sáng tạo cùng {{friend.name}}", [
                sd("creativity", 6), sd("careerSkill", 5), rd("friend", "closeness", 10),
                md(150000, "Phần thưởng khuyến khích cuộc thi sáng tạo khu phố"),
                {"type": "unlockOpportunity", "key": "creative_fair_alumni", "title": "Nhóm sáng tạo khu phố", "category": "community"},
                {"type": "grantAchievement", "key": "butterfly_first_chain"}
            ]),
            ch("cheer_from_side", "Cổ vũ {{friend.name}} và góp ý từ xa", [
                sd("social", 3), rd("friend", "trust", 4)
            ])
        ],
        weight=60, cd=16, max_occ=1, prio="high",
        actors=[{"slot": "friend", "relationship": "friend", "role": "friend"}],
        cond={"all": [{"type": "hasFlag", "key": "study_partner_followup"}, {"type": "hasMemory", "key": "helped_friend_study"}]},
        tags=["helped_friend_study", "friendship", "butterfly_payoff"]
    ))

    # 3
    events.append(ev(
        "school.drawing_corner.v1", "childhood", 6, 14,
        "Góc triển lãm tranh tường",
        "Trường học khu phố mở bảng trưng bày ý tưởng về thành phố tương lai. Nhiều bạn đã dán tranh vẽ và mô hình giấy.",
        [
            ch("submit_idea", "Vẽ bản đồ khu phố mơ ước và dán lên bảng", [
                sd("creativity", 5), sd("reputation", 3), mem("exhibited_neighborhood_map", None, 65, 55)
            ]),
            ch("admire_others", "Xem tác phẩm của các bạn để học hỏi thêm", [
                sd("openness", 3), sd("mood", 3)
            ])
        ],
        tags=["childhood", "creativity", "school"]
    ))

    # 4
    events.append(ev(
        "school.curiosity_quiz.v1", "childhood", 6, 17,
        "Câu đố khoa học cuối tuần",
        "Bảng tin ở quảng trường đăng một câu đố vui về năng lượng sạch và quy hoạch giao thông xanh.",
        [
            ch("solve_carefully", "Tìm tài liệu và gửi câu trả lời chi tiết", [
                sd("knowledge", 4), sd("persistence", 3), md(50000, "Phần thưởng giải câu đố khoa học")
            ], {"type": "statAtLeast", "stat": "knowledge", "value": 30}, "Cần Học thuật >= 30."),
            ch("read_solution", "Đọc phần giải thích để mở rộng hiểu biết", [
                sd("curiosity", 3), sd("knowledge", 2)
            ])
        ],
        tags=["childhood", "science"]
    ))

    # 5
    events.append(ev(
        "school.class_monitor.v1", "childhood", 7, 15,
        "Bầu ban cán sự lớp",
        "{{mentor.name}} hỏi xem có bạn nào muốn thử đảm nhận vai trò tổ trưởng học tập trong học kỳ này không.",
        [
            ch("volunteer", "Xung phong nhận nhiệm vụ tổ trưởng", [
                sd("reputation", 5), sd("social", 4), sd("energy", -10),
                rd("mentor", "trust", 6), mem("early_leadership", "mentor", 70, 65)
            ]),
            ch("support_peer", "Đề cử bạn khác và nhận phụ trách bảng tin lớp", [
                sd("belonging", 4), sd("creativity", 3)
            ]),
            ch("pass", "Tập trung vào việc học cá nhân kỳ này", [
                sd("knowledge", 3), sd("energy", 4)
            ])
        ],
        actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["school", "leadership"]
    ))

    # 6
    events.append(ev(
        "school.science_model.v1", "childhood", 8, 16,
        "Mô hình nhà chống nóng bằng bìa cứng",
        "Giờ thực hành khoa học yêu cầu mỗi nhóm làm một mô hình nhà thông gió tự nhiên.",
        [
            ch("build_detailed", "Thiết kế tỉ mỉ và thử nghiệm nhiều lần", [
                sd("careerSkill", 4), sd("persistence", 4), sd("energy", -10),
                mem("built_eco_model", None, 75, 65),
                {"type": "scheduleEffect", "delayTicks": 8, "expiryTicks": 40,
                 "requiredMemoryTag": "built_eco_model",
                 "effect": {"type": "addFlag", "key": "eco_design_interest", "text": "Ký ức làm mô hình nhà xanh thuở nhỏ khơi gợi niềm yêu thích kỹ thuật bền vững."}}
            ]),
            ch("team_present", "Phụ trách phần thuyết trình trước lớp", [
                sd("social", 5), sd("reputation", 3)
            ])
        ],
        tags=["school", "engineering", "butterfly_seed"]
    ))

    # 7
    events.append(ev(
        "school.library_helper.v1", "childhood", 7, 16,
        "Phụ xếp sách ở thư viện trường",
        "Sau giờ tan học, kệ sách thiếu nhi bị xáo trộn vì trời mưa các bạn vào trú đông.",
        [
            ch("stay_help", "Ở lại 30 phút phân loại lại từng ngăn sách", [
                sd("persistence", 3), sd("reputation", 4), rd("mentor", "trust", 6),
                mem("helped_organize_library", "mentor", 75, 60)
            ]),
            ch("quick_tidy", "Xếp gọn một kệ rồi về sớm", [
                sd("belonging", 2), sd("energy", 3)
            ])
        ],
        actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["school", "library"]
    ))

    # 8
    events.append(ev(
        "school.sports_day.v1", "childhood", 6, 17,
        "Hội khỏe phù đổng khu phố",
        "Sân trường rộn ràng tiếng cổ vũ với các môn chạy tiếp sức, kéo co và nhảy dây đồng đội.",
        [
            ch("join_relay", "Đăng ký đội chạy tiếp sức cùng các bạn", [
                sd("health", 5), sd("belonging", 5), sd("energy", -10)
            ]),
            ch("cheer_squad", "Vẽ băng rôn và làm đội cổ vũ", [
                sd("creativity", 4), sd("mood", 5)
            ])
        ],
        tags=["school", "health"]
    ))

    # 9
    events.append(ev(
        "school.lost_pencilcase.v1", "childhood", 6, 12,
        "Chiếc hộp bút bị bỏ quên",
        "{{player.name}} nhặt được một chiếc hộp bút vẽ rất đẹp bị bỏ quên dưới ghế đá sân trường.",
        [
            ch("return_office", "Đem gửi phòng giáo vụ để tìm chủ nhân", [
                sd("reputation", 6), sd("caution", 3), mem("returned_lost_item", None, 80, 50)
            ]),
            ch("ask_around", "Đi hỏi từng lớp gần đó xem ai làm rơi", [
                sd("social", 4), sd("belonging", 4)
            ])
        ],
        tags=["childhood", "character"]
    ))

    # 10
    events.append(ev(
        "school.music_choir.v1", "childhood", 8, 17,
        "Buổi tập văn nghệ khai giảng",
        "{{friend.name}} rủ {{player.name}} tham gia nhóm hát tốp ca chuẩn bị cho lễ khai giảng.",
        [
            ch("join_choir", "Tham gia tập luyện đều đặn mỗi cuối tuần", [
                sd("creativity", 4), sd("social", 4), rd("friend", "closeness", 6), sd("energy", -8)
            ]),
            ch("help_sound", "Hỗ trợ chuẩn bị sân khấu và hậu cần", [
                sd("careerSkill", 3), sd("belonging", 4)
            ]),
            ch("watch", "Làm khán giả cổ vũ từ hàng ghế đầu", [
                sd("mood", 4), sd("energy", 4)
            ])
        ],
        actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["school", "hobby"]
    ))

    # 11
    events.append(ev(
        "school.math_challenge.v1", "childhood", 9, 17,
        "Kỳ thi giải toán đồng đội",
        "Đề thi năm nay có nhiều bài toán logic thực tế đòi hỏi phân tích bình tĩnh thay vì học thuộc.",
        [
            ch("train_hard", "Ôn luyện nghiêm túc suốt hai tuần trước thi", [
                sd("knowledge", 6), sd("persistence", 5), sd("energy", -12),
                mem("math_team_experience", None, 70, 60)
            ]),
            ch("casual_try", "Tham gia với tâm thế trải nghiệm nhẹ nhàng", [
                sd("knowledge", 3), sd("mood", 3)
            ])
        ],
        tags=["school", "education"]
    ))

    # 12
    events.append(ev(
        "school.midterm_slump.v1", "childhood", 10, 17,
        "Điểm kiểm tra thấp hơn mong đợi",
        "Một bài kiểm tra tuần này không đạt kết quả như {{player.name}} kỳ vọng, khiến bạn hơi chùng xuống.",
        [
            ch("review_mistakes", "Xem kỹ từng lỗi sai và nhờ {{mentor.name}} hướng dẫn lại", [
                sd("knowledge", 5), sd("persistence", 5), rd("mentor", "trust", 4), sd("mood", 2)
            ]),
            ch("take_break", "Nghỉ một buổi chiều cho khuây khỏa rồi lập kế hoạch mới", [
                sd("mood", 6), sd("energy", 8), sd("caution", 2)
            ])
        ],
        actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["school", "resilience"]
    ))

    # 13
    events.append(ev(
        "school.summer_camp.v1", "childhood", 9, 16,
        "Trại hè kỹ năng sống",
        "Khu phố tổ chức trại hè 3 ngày tại công viên với các trò chơi dựng lều, sơ cứu cơ bản và làm việc nhóm.",
        [
            ch("join_full", "Đăng ký tham gia trọn khóa (100.000 ₫)", [
                md(-100000, "Phí tham gia trại hè kỹ năng sống"),
                sd("social", 6), sd("health", 4), sd("openness", 5), mem("summer_camp_friends", None, 80, 60)
            ], {"type": "cashAtLeast", "value": 100000}, "Cần 100.000 ₫."),
            ch("day_volunteer", "Tham gia buổi giao lưu mở cửa miễn phí ngày cuối", [
                sd("belonging", 4), sd("mood", 4)
            ])
        ],
        tags=["childhood", "community"]
    ))

    # 14
    events.append(ev(
        "school.senior_orientation.v1", "childhood", 15, 17,
        "Ngã rẽ sau trung học phổ thông",
        "Kỳ thi cuối cấp đang đến gần. {{mentor.name}} tổ chức buổi trò chuyện về 4 hướng đi: Đại học, Học nghề, Đi làm sớm hoặc Tự học dự án.",
        [
            ch("plan_uni", "Chuẩn bị hồ sơ hướng tới Đại học và săn học bổng", [
                sd("knowledge", 6), sd("persistence", 4), flag("goal_university")
            ]),
            ch("plan_vocational", "Tìm hiểu các trường đào tạo nghề thực hành", [
                sd("careerSkill", 6), sd("caution", 3), flag("goal_vocational")
            ]),
            ch("plan_explore", "Giữ tâm thế mở, kết hợp làm dự án và khám phá", [
                sd("creativity", 5), sd("openness", 5), flag("goal_explore")
            ])
        ],
        weight=30, max_occ=1, prio="high",
        actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["school", "transition"]
    ))

    # 15
    events.append(ev(
        "school.graduation_album.v1", "childhood", 17, 18,
        "Cuốn lưu bút cuối cấp",
        "Những ngày cuối cùng ở trường phổ thông trôi thật nhanh. {{friend.name}} đưa bạn cuốn sổ lưu bút đầy chữ ký.",
        [
            ch("write_heartfelt", "Viết những kỷ niệm chân thành và hẹn giữ liên lạc", [
                sd("mood", 8), rd("friend", "closeness", 8), rd("friend", "trust", 6),
                mem("highschool_promise", "friend", 90, 85),
                {"type": "educationTransition", "key": "graduate"}
            ]),
            ch("photo_group", "Chụp một tấm ảnh kỷ niệm cả nhóm trước cổng trường", [
                sd("belonging", 6), sd("mood", 6), {"type": "educationTransition", "key": "graduate"}
            ])
        ],
        weight=45, max_occ=1, prio="high",
        actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["school", "milestone"]
    ))

    # =========================================================================
    # GROUP 2: EDUCATION & SKILLS (10 events)
    # =========================================================================
    # 16
    events.append(ev(
        "library.mentor_book.v1", "education", 6, 45,
        "Cuốn sách gợi mở ở thư viện",
        "{{mentor.name}} vừa xếp lên kệ một cuốn sách thú vị về cách thiết kế không gian sống xanh và gợi ý {{player.name}} đọc thử.",
        [
            ch("borrow_and_notes", "Mượn về đọc kỹ và tóm tắt ý chính", [
                sd("knowledge", 4), sd("curiosity", 3), rd("mentor", "trust", 5),
                mem("mentor_book_discussed", "mentor", 65, 60)
            ]),
            ch("skim_pages", "Xem lướt vài chương tranh minh họa", [
                sd("creativity", 3), sd("mood", 3)
            ])
        ],
        actors=[{"slot": "mentor", "relationship": "mentor", "role": "mentor"}],
        cond={"type": "hasActor", "slot": "mentor"},
        tags=["library", "mentor", "reading"]
    ))

    # 17
    events.append(ev(
        "edu.scholarship_review.v1", "education", 18, 25,
        "Hội đồng xét học bổng khuyến học",
        "Quỹ khuyến học địa phương mở đợt xét duyệt học bổng dành cho người học có thành tích ổn định và tinh thần cộng đồng.",
        [
            ch("apply_scholarship", "Nộp hồ sơ bảng điểm và minh chứng hoạt động", [
                md(1500000, "Học bổng khuyến học khu phố"),
                sd("reputation", 6), sd("mood", 8), mem("won_scholarship", None, 90, 80),
                {"type": "grantAchievement", "key": "scholarship_winner"}
            ], {"type": "statAtLeast", "stat": "knowledge", "value": 55}, "Cần Học thuật >= 55."),
            ch("ask_feedback", "Xin tư vấn tiêu chí để chuẩn bị cho đợt sau", [
                sd("knowledge", 3), sd("persistence", 4)
            ])
        ],
        max_occ=2, tags=["education", "scholarship"]
    ))

    # 18
    events.append(ev(
        "edu.coding_bootcamp.v1", "education", 14, 40,
        "Lớp học lập trình & dữ liệu mở",
        "Thư viện cộng đồng mở lớp thực hành tư duy lập trình cơ bản kéo dài cuối tuần.",
        [
            ch("enroll_course", "Đóng phí tài liệu 250.000 ₫ và học trọn khóa", [
                md(-250000, "Tài liệu lớp lập trình cộng đồng"),
                sd("careerSkill", 7), sd("knowledge", 5), sd("energy", -12), flag("learned_coding_basics")
            ], {"type": "cashAtLeast", "value": 250000}, "Cần 250.000 ₫."),
            ch("audit_open", "Tham dự buổi giới thiệu miễn phí", [
                sd("curiosity", 4), sd("knowledge", 2)
            ])
        ],
        tags=["education", "technology"]
    ))

    # 19
    events.append(ev(
        "edu.foreign_language.v1", "education", 12, 55,
        "Câu lạc bộ ngoại ngữ giao tiếp",
        "Một nhóm bạn trẻ gặp nhau mỗi tối thứ Năm để luyện nói ngoại ngữ qua các chủ đề đời sống.",
        [
            ch("speak_actively", "Mạnh dạn thuyết trình một chủ đề ngắn", [
                sd("social", 5), sd("knowledge", 5), sd("openness", 4), sd("energy", -8)
            ]),
            ch("listen_first", "Nghe và ghi chép từ vựng mới trước", [
                sd("knowledge", 4), sd("caution", 2)
            ])
        ],
        tags=["education", "language"]
    ))

    # 20
    events.append(ev(
        "edu.pivot_major.v1", "education", 19, 32,
        "Cảm giác ngành học chưa thật sự hợp",
        "Sau một thời gian học, {{player.name}} nhận ra mình hứng thú với lĩnh vực khác hơn so với lựa chọn ban đầu.",
        [
            ch("add_minor", "Học bổ sung kỹ năng chéo ngành thay vì bỏ ngang", [
                sd("creativity", 5), sd("careerSkill", 5), sd("energy", -12), mem("cross_disciplinary", None, 70, 75)
            ]),
            ch("switch_clean", "Trao đổi với {{mentor.name}} để lên lộ trình chuyển hướng", [
                sd("openness", 6), sd("mood", 5), rd("mentor", "trust", 4),
                {"type": "educationTransition", "key": "continuing_ed"}
            ]),
            ch("stay_course", "Kiên trì hoàn thành chặng hiện tại rồi tính tiếp", [
                sd("persistence", 6), sd("knowledge", 4)
            ])
        ],
        max_occ=1, actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["education", "career"]
    ))

    # 21
    events.append(ev(
        "edu.public_speaking.v1", "education", 14, 50,
        "Diễn đàn chia sẻ ý tưởng trẻ",
        "Ban tổ chức mời những người có kinh nghiệm tự học lên sân khấu kể lại hành trình vượt qua khó khăn.",
        [
            ch("take_stage", "Nhận lời chia sẻ câu chuyện thật của mình", [
                sd("social", 6), sd("reputation", 6), sd("energy", -10)
            ]),
            ch("join_audience", "Ngồi nghe và kết nối sau buổi nói chuyện", [
                sd("openness", 4), sd("social", 3)
            ])
        ],
        tags=["education", "social"]
    ))

    # 22
    events.append(ev(
        "edu.online_mooc.v1", "education", 16, 65,
        "Khóa tự học chuyên sâu buổi tối",
        "Một bộ tài liệu tự học chất lượng cao về quản trị dự án và tư duy hệ thống vừa được mở miễn phí.",
        [
            ch("finish_all", "Kiên trì học hết 6 chương và làm bài tập thực hành", [
                sd("knowledge", 6), sd("careerSkill", 5), sd("persistence", 4), sd("energy", -12)
            ]),
            ch("bookmark_parts", "Chọn đọc 2 chương sát công việc nhất", [
                sd("knowledge", 3), sd("caution", 2)
            ])
        ],
        tags=["education", "self_study"]
    ))

    # 23
    events.append(ev(
        "edu.capstone_thesis.v1", "education", 20, 28,
        "Đề tài tốt nghiệp / Dự án cuối khóa",
        "Đã đến lúc chọn đề tài tổng kết giai đoạn đào tạo để tạo dấu ấn trong hồ sơ năng lực.",
        [
            ch("real_community_topic", "Chọn đề tài giải quyết bài toán thực tế cho Phường Nắng Mới", [
                sd("careerSkill", 7), sd("belonging", 5), sd("reputation", 6),
                mem("community_capstone", None, 85, 80)
            ]),
            ch("research_deep", "Đi sâu nghiên cứu học thuật thuần túy", [
                sd("knowledge", 8), sd("persistence", 5)
            ])
        ],
        max_occ=1, tags=["education", "milestone"]
    ))

    # 24
    events.append(ev(
        "edu.workshop_craft.v1", "education", 13, 60,
        "Xưởng thực hành thủ công & thiết kế",
        "Một nghệ nhân ghé khu phố hướng dẫn cách làm đồ gỗ nhỏ và sổ tay tái chế.",
        [
            ch("join_bench", "Tham gia thực hành (120.000 ₫ nguyên liệu)", [
                md(-120000, "Nguyên liệu xưởng thủ công"),
                sd("creativity", 7), sd("mood", 6)
            ], {"type": "cashAtLeast", "value": 120000}, "Cần 120.000 ₫."),
            ch("observe", "Đứng xem quy trình làm và trò chuyện", [
                sd("curiosity", 4), sd("mood", 3)
            ])
        ],
        tags=["education", "creativity"]
    ))

    # 25
    events.append(ev(
        "edu.lifelong_seminar.v1", "education", 35, 78,
        "Lớp học kỹ năng mới ở tuổi trung niên",
        "Không bao giờ là quá muộn để học điều mới: thư viện mở lớp nhiếp ảnh và viết hồi ký.",
        [
            ch("join_memoir", "Tham gia lớp viết hồi ký và chia sẻ trải nghiệm sống", [
                sd("creativity", 5), sd("mood", 7), sd("belonging", 5)
            ]),
            ch("join_photo", "Thử sức với nhiếp ảnh đường phố khu phố", [
                sd("curiosity", 5), sd("health", 3), sd("mood", 5)
            ])
        ],
        tags=["education", "later_life"]
    ))

    # =========================================================================
    # GROUP 3: CAREER & PROJECTS (12 events)
    # =========================================================================
    # 26
    events.append(ev(
        "teen.skill_workshop.v1", "career", 12, 30,
        "Hội thảo định hướng kỹ năng",
        "{{mentor.name}} giới thiệu một buổi thực hành kỹ năng thiết kế dự án tại thư viện.",
        [
            ch("attend_full", "Tham gia trọn buổi và trình bày ý tưởng", [
                sd("careerSkill", 6), sd("social", 3), sd("energy", -10), rd("mentor", "trust", 6)
            ]),
            ch("take_handout", "Xin tài liệu về tự nghiên cứu khi rảnh", [sd("knowledge", 3)])
        ],
        actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["career", "mentor", "workshop"]
    ))

    # 27
    events.append(ev(
        "adult.local_project.v1", "career", 18, 75,
        "Sáng kiến cộng đồng khu phố",
        "Phường Nắng Mới kêu gọi người dân đề xuất cải tiến không gian công cộng và lớp học kỹ năng số.",
        [
            ch("lead_proposal", "Soạn đề xuất và điều phối nhóm tình nguyện", [
                sd("reputation", 6), sd("careerSkill", 4), sd("belonging", 5),
                md(400000, "Thù lao điều phối dự án cộng đồng")
            ]),
            ch("support_quietly", "Tham gia góp ý nhỏ trong buổi họp", [sd("belonging", 3), sd("mood", 3)])
        ],
        tags=["career", "community", "adult"]
    ))

    # 28
    events.append(ev(
        "career.first_interview.v1", "career", 18, 30,
        "Cơ hội thực tập đầu tiên",
        "Một xưởng thiết kế và công nghệ trong thành phố đang tuyển thực tập sinh hỗ trợ dự án quý này.",
        [
            ch("prepare_portfolio", "Chuẩn bị hồ sơ kỹ lưỡng và tham gia phỏng vấn", [
                sd("careerSkill", 6), sd("social", 4), md(1200000, "Trợ cấp thực tập đầu tiên"),
                mem("first_internship", None, 80, 75)
            ], {"type": "statAtLeast", "stat": "careerSkill", "value": 25}, "Cần Kỹ năng nghề >= 25."),
            ch("shadow_day", "Xin đến tham quan môi trường làm việc một buổi", [
                sd("curiosity", 4), sd("careerSkill", 3)
            ])
        ],
        max_occ=2, tags=["career", "internship"]
    ))

    # 29
    events.append(ev(
        "career.project_setback.v1", "career", 20, 58,
        "Dự án thử nghiệm chưa đạt kỳ vọng",
        "Một dự án cá nhân hoặc công việc nhóm gặp trục trặc kỹ thuật sát hạn nộp, buộc cả đội phải đánh giá lại.",
        [
            ch("postmortem", "Bình tĩnh phân tích nguyên nhân và rút kinh nghiệm viết thành tài liệu", [
                sd("careerSkill", 6), sd("persistence", 6), sd("caution", 4),
                mem("learned_from_setback", None, 40, 80),
                {"type": "scheduleEffect", "delayTicks": 4, "expiryTicks": 24,
                 "requiredMemoryTag": "learned_from_setback",
                 "effect": {"type": "addFlag", "key": "resilient_problem_solver", "text": "Bài học từ lần vấp ngã trước giúp bạn xử lý khủng hoảng cực kỳ điềm tĩnh."}}
            ]),
            ch("overtime_fix", "Cố gắng sửa gấp qua đêm để kịp bản rút gọn", [
                sd("reputation", 4), sd("energy", -18), sd("health", -5)
            ])
        ],
        tags=["career", "resilience", "butterfly_seed"]
    ))

    # 30
    events.append(ev(
        "career.butterfly_crisis_win.v1", "career", 22, 65,
        "Gỡ nút thắt cho dự án lớn",
        "Một dự án quan trọng đang đứng trước nguy cơ trễ hạn với đúng kiểu sự cố bạn từng gặp trước đây!",
        [
            ch("apply_playbook", "Áp dụng ngay kinh nghiệm cũ giúp cả nhóm vượt ải", [
                sd("reputation", 9), sd("careerSkill", 6), md(2500000, "Thưởng hoàn thành dự án xuất sắc"),
                {"type": "grantAchievement", "key": "phoenix_builder"}
            ]),
            ch("coach_team", "Hướng dẫn đồng nghiệp cùng tháo gỡ để cả nhóm trưởng thành", [
                sd("social", 6), sd("belonging", 6), md(1500000, "Thưởng dẫn dắt nhóm")
            ])
        ],
        weight=50, max_occ=1, prio="high",
        cond={"type": "hasFlag", "key": "resilient_problem_solver"},
        tags=["learned_from_setback", "career", "butterfly_payoff"]
    ))

    # 31
    events.append(ev(
        "career.friend_collab.v1", "career", 21, 55,
        "Lời mời cộng tác từ người bạn cũ",
        "{{friend.name}} đang khởi động một dự án dịch vụ xanh và tin tưởng mời {{player.name}} tham gia cùng.",
        [
            ch("co_build", "Góp công sức xây dựng cùng {{friend.name}}", [
                sd("careerSkill", 6), sd("creativity", 5), rd("friend", "trust", 8),
                md(1800000, "Chia sẻ doanh thu dự án cộng tác"), mem("built_with_friend", "friend", 85, 80)
            ]),
            ch("advise_free", "Góp ý chiến lược cuối tuần vì lịch hiện tại đang kín", [
                rd("friend", "closeness", 5), sd("social", 3)
            ])
        ],
        actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["career", "friendship"]
    ))

    # 32
    events.append(ev(
        "career.market_shift.v1", "career", 22, 60,
        "Làn sóng công cụ mới thay đổi ngành nghề",
        "Thị trường xuất hiện quy trình làm việc mới khiến nhiều công việc cũ giảm nhu cầu, trong khi kỹ năng phân tích tăng mạnh.",
        [
            ch("upskill_fast", "Đầu tư 500.000 ₫ học công cụ mới và cập nhật quy trình", [
                md(-500000, "Khóa cập nhật kỹ năng nghề"),
                sd("careerSkill", 8), sd("openness", 5), sd("energy", -10)
            ], {"type": "cashAtLeast", "value": 500000}, "Cần 500.000 ₫."),
            ch("focus_human", "Tập trung vào kỹ năng giao tiếp và cố vấn khó thay thế", [
                sd("social", 6), sd("reputation", 4)
            ])
        ],
        tags=["career", "market"]
    ))

    # 33
    events.append(ev(
        "career.mentoring_junior.v1", "career", 28, 68,
        "Hướng dẫn người mới vào nghề",
        "Một bạn trẻ mới ra trường rất ngưỡng mộ cách làm việc của {{player.name}} và mong được bạn kèm cặp vài tuần.",
        [
            ch("mentor_well", "Dành thời gian chia sẻ tận tình cả kinh nghiệm thành công lẫn thất bại", [
                sd("reputation", 7), sd("belonging", 6), sd("energy", -8), mem("mentored_next_gen", None, 85, 75)
            ]),
            ch("share_guide", "Gửi bộ ghi chú quy trình và hẹn cà phê giải đáp", [
                sd("social", 4), sd("mood", 4)
            ])
        ],
        tags=["career", "mentoring"]
    ))

    # 34
    events.append(ev(
        "career.city_offer.v1", "career", 24, 52,
        "Đề nghị công tác ngắn hạn ở thành phố lân cận",
        "Một đối tác mời bạn tham gia triển khai dự án 3 tháng với mức thù lao hấp dẫn nhưng ít thời gian ở nhà.",
        [
            ch("accept_trip", "Nhận lời đi công tác để mở rộng tầm nhìn", [
                md(3500000, "Thù lao công tác dự án liên tỉnh"),
                sd("careerSkill", 6), sd("openness", 5), sd("energy", -14)
            ]),
            ch("remote_hybrid", "Đề xuất làm việc từ xa kết hợp họp định kỳ", [
                md(2000000, "Thù lao cộng tác từ xa"),
                sd("mood", 5), sd("caution", 3)
            ])
        ],
        tags=["career", "opportunity"]
    ))

    # 35
    events.append(ev(
        "career.small_studio.v1", "career", 26, 60,
        "Ý tưởng mở góc dịch vụ nhỏ cuối tuần",
        "Nhờ uy tín tích lũy lâu nay, nhiều người hỏi đặt hàng dịch vụ tư vấn/thiết kế riêng từ {{player.name}}.",
        [
            ch("launch_micro", "Bỏ vốn nhỏ 1.000.000 ₫ chuẩn bị công cụ chuyên nghiệp", [
                md(-1000000, "Đầu tư công cụ làm việc độc lập"),
                sd("careerSkill", 5), sd("creativity", 5), flag("has_side_studio"),
                {"type": "scheduleEffect", "delayTicks": 3, "expiryTicks": 20,
                 "requiredFlag": "has_side_studio",
                 "effect": {"type": "moneyDelta", "amountVnd": 2800000, "text": "Doanh thu quý đầu từ góc dịch vụ cá nhân"}}
            ], {"type": "cashAtLeast", "value": 1000000}, "Cần 1.000.000 ₫ vốn ban đầu."),
            ch("keep_hobby", "Chỉ nhận giúp vài đơn nhỏ không cần đầu tư lớn", [
                md(600000, "Thu nhập nhỏ cuối tuần"), sd("mood", 4)
            ])
        ],
        tags=["career", "business", "butterfly_seed"]
    ))

    # 36
    events.append(ev(
        "career.work_life_balance.v1", "career", 25, 62,
        "Nhịp công việc dồn dập cuối năm",
        "Khối lượng công việc quý này tăng mạnh. Bạn cần chọn giữa việc chạy nước rút hay giữ cân bằng sức khỏe.",
        [
            ch("pace_healthy", "Sắp xếp lại ưu tiên và giữ giờ nghỉ hợp lý", [
                sd("health", 6), sd("mood", 6), sd("caution", 4)
            ]),
            ch("push_bonus", "Tăng tốc hoàn thành sớm để nhận thưởng quý", [
                md(2200000, "Thưởng tiến độ cuối năm"), sd("reputation", 4), sd("energy", -18), sd("health", -4)
            ])
        ],
        tags=["career", "health"]
    ))

    # 37
    events.append(ev(
        "career.handover_legacy.v1", "career", 55, 76,
        "Bàn giao dự án cho thế hệ kế tiếp",
        "Những dự án tâm huyết bạn góp công xây dựng nay đã có lớp trẻ sẵn sàng tiếp bước.",
        [
            ch("document_legacy", "Viết lại toàn bộ kinh nghiệm và trao quyền tin tưởng", [
                sd("reputation", 8), sd("belonging", 8), sd("mood", 8),
                {"type": "grantAchievement", "key": "wise_mentor"}
            ]),
            ch("stay_advisor", "Giữ vai trò cố vấn danh dự mỗi quý ghé thăm một lần", [
                sd("social", 5), sd("mood", 6)
            ])
        ],
        max_occ=1, tags=["career", "later_life"]
    ))

    # =========================================================================
    # GROUP 4: RELATIONSHIPS & FAMILY (12 events)
    # =========================================================================
    # 38
    events.append(ev(
        "rel.family_cooking.v1", "relationship", 6, 30,
        "Bữa cơm cuối tuần cùng gia đình",
        "{{family.name}} đang chuẩn bị nấu món truyền thống của nhà và rủ {{player.name}} vào bếp phụ một tay.",
        [
            ch("learn_recipe", "Học cách nêm nếm và ghi nhớ bí quyết gia đình", [
                sd("mood", 6), sd("belonging", 5), rd("family", "closeness", 7),
                mem("family_recipe_memory", "family", 85, 70)
            ]),
            ch("set_table", "Dọn bàn và kể chuyện trường lớp cho cả nhà nghe", [
                sd("social", 4), rd("family", "closeness", 4)
            ])
        ],
        actors=[{"slot": "family", "relationship": "family"}],
        tags=["family", "cozy"]
    ))

    # 39
    events.append(ev(
        "rel.friend_misunderstanding.v1", "relationship", 10, 50,
        "Hiểu lầm nhỏ giữa hai người bạn",
        "Vì lịch bận rộn và tin nhắn hiểu nhầm ý, không khí giữa {{player.name}} và {{friend.name}} mấy hôm nay hơi gượng gạo.",
        [
            ch("talk_honestly", "Chủ động hẹn gặp nói chuyện thẳng thắn và lắng nghe", [
                rd("friend", "trust", 8), rd("friend", "closeness", 6), sd("social", 4),
                mem("resolved_conflict_kindly", "friend", 75, 70)
            ]),
            ch("send_note", "Gửi lời nhắn xin lỗi ngắn gọn và cho nhau chút thời gian", [
                rd("friend", "trust", 3), sd("caution", 3)
            ])
        ],
        actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["friendship", "conflict"]
    ))

    # 40
    events.append(ev(
        "rel.friend_moving_away.v1", "relationship", 16, 45,
        "Người bạn sắp chuyển sang quận khác",
        "{{friend.name}} thông báo gia đình hoặc công việc mới chuyển sang khu vực xa hơn, sẽ ít gặp mặt thường xuyên.",
        [
            ch("farewell_gift", "Tổ chức buổi tiễn nhỏ ấm áp và giữ thói quen hỏi thăm", [
                md(-80000, "Quà chia tay nhỏ tặng bạn"),
                rd("friend", "closeness", 8), rd("friend", "trust", 6),
                mem("kept_long_distance_friend", "friend", 80, 75)
            ], {"type": "cashAtLeast", "value": 80000}, "Cần 80.000 ₫."),
            ch("warm_hug", "Ngồi trò chuyện một buổi chiều thật lâu ở công viên", [
                rd("friend", "closeness", 6), sd("mood", 4)
            ])
        ],
        max_occ=2, actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["friendship", "life_change"]
    ))

    # 41
    events.append(ev(
        "rel.old_friend_reunion.v1", "relationship", 22, 75,
        "Tình cờ gặp lại người bạn năm xưa",
        "Giữa Quảng trường Phường Nắng Mới, {{player.name}} bất ngờ nghe tiếng gọi quen thuộc — chính là {{friend.name}}!",
        [
            ch("catch_up_long", "Ngồi quán trà kể lại bao chuyện đổi thay suốt những năm qua", [
                rd("friend", "closeness", 10), sd("mood", 8), sd("belonging", 5)
            ]),
            ch("exchange_plans", "Hẹn cùng tham gia một hoạt động cộng đồng dịp tới", [
                rd("friend", "trust", 6), sd("social", 4)
            ])
        ],
        actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["friendship", "reunion"]
    ))

    # 42
    events.append(ev(
        "rel.mentor_advice.v1", "relationship", 14, 60,
        "Buổi trà chiều cùng người hướng dẫn",
        "{{mentor.name}} mời bạn ghé góc yên tĩnh trò chuyện về những lựa chọn dài hạn trong cuộc sống.",
        [
            ch("ask_career", "Hỏi kinh nghiệm chọn nghề và giữ lửa đam mê", [
                sd("careerSkill", 4), sd("persistence", 4), rd("mentor", "trust", 6)
            ]),
            ch("ask_balance", "Hỏi cách giữ sự bình an khi cuộc sống thay đổi nhanh", [
                sd("mood", 6), sd("caution", 4), rd("mentor", "closeness", 6)
            ])
        ],
        actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["mentor", "wisdom"]
    ))

    # 43
    events.append(ev(
        "rel.family_milestone.v1", "relationship", 18, 65,
        "Ngày kỷ niệm ấm cúng của gia đình",
        "Cả nhà dự định làm một bữa tiệc nhỏ mừng cột mốc đáng nhớ của {{family.name}}.",
        [
            ch("prepare_dinner", "Đóng góp 300.000 ₫ chuẩn bị bánh và hoa tươi", [
                md(-300000, "Chuẩn bị bữa tiệc kỷ niệm gia đình"),
                rd("family", "closeness", 10), sd("mood", 8), sd("belonging", 6)
            ], {"type": "cashAtLeast", "value": 300000}, "Cần 300.000 ₫."),
            ch("handmade_card", "Tự tay làm tấm thiệp và khung ảnh kỷ niệm", [
                sd("creativity", 5), rd("family", "closeness", 8), sd("mood", 6)
            ])
        ],
        actors=[{"slot": "family", "relationship": "family"}],
        tags=["family", "celebration"]
    ))

    # 44
    events.append(ev(
        "rel.neighbor_help.v1", "relationship", 12, 75,
        "Hàng xóm cần phụ khiêng đồ chuyển nhà",
        "Gia đình mới chuyển tới dãy nhà bên cạnh đang loay hoay với mấy thùng sách nặng trước cơn mưa.",
        [
            ch("lend_hand", "Xắn tay ra phụ chuyển đồ vào hiên nhà", [
                sd("belonging", 6), sd("reputation", 5), sd("energy", -8), mem("welcomed_new_neighbor", None, 80, 55)
            ]),
            ch("bring_water", "Mang vài ly nước mát sang mời mọi người nghỉ tay", [
                sd("social", 4), sd("belonging", 4)
            ])
        ],
        tags=["relationship", "community"]
    ))

    # 45
    events.append(ev(
        "rel.family_support_adult.v1", "relationship", 24, 65,
        "Sửa sang lại góc hiên nhà cũ",
        "Mái hiên nhà đã phai màu sau nhiều mùa nắng mưa. {{family.name}} muốn sơn sửa lại cho sáng sủa.",
        [
            ch("fund_renovation", "Góp 1.200.000 ₫ và cùng cả nhà sơn lại hiên", [
                md(-1200000, "Sửa sang góc hiên nhà gia đình"),
                rd("family", "trust", 9), sd("belonging", 7), sd("mood", 7)
            ], {"type": "cashAtLeast", "value": 1200000}, "Cần 1.200.000 ₫."),
            ch("diy_clean", "Cuối tuần về dọn dẹp và trồng thêm chậu hoa treo", [
                rd("family", "closeness", 6), sd("creativity", 4), sd("energy", -8)
            ])
        ],
        actors=[{"slot": "family", "relationship": "family"}],
        tags=["family", "home"]
    ))

    # 46
    events.append(ev(
        "rel.companion_milestone.v1", "relationship", 25, 48,
        "Người bạn đồng hành cùng chí hướng",
        "Sau nhiều năm cùng sẻ chia sở thích và mục tiêu sống lành mạnh, {{player.name}} cảm thấy thật vững lòng khi có người đồng hành tin cậy.",
        [
            ch("build_home_together", "Cùng nhau lập kế hoạch dài hạn xây dựng tổ ấm bình yên", [
                sd("mood", 10), sd("belonging", 10), flag("has_life_companion"),
                mem("chosen_life_companion", None, 95, 90)
            ]),
            ch("stay_independent", "Trân trọng tình bạn sâu sắc và giữ nhịp sống tự do", [
                sd("openness", 6), sd("mood", 6)
            ])
        ],
        max_occ=1, tags=["relationship", "milestone"]
    ))

    # 47
    events.append(ev(
        "rel.mentor_gratitude.v1", "relationship", 30, 72,
        "Ghé thăm người thầy năm cũ",
        "Nhiều năm đã trôi qua kể từ ngày đầu bạn gặp {{mentor.name}}. Nay bạn có dịp mang một món quà nhỏ quay lại thăm.",
        [
            ch("visit_and_thank", "Kể lại những điều bạn đã áp dụng từ lời khuyên năm xưa", [
                rd("mentor", "closeness", 10), sd("mood", 9), sd("belonging", 6)
            ]),
            ch("write_letter", "Viết một bức thư cảm ơn gửi kèm cuốn sách hay", [
                rd("mentor", "trust", 8), sd("creativity", 4)
            ])
        ],
        actors=[{"slot": "mentor", "relationship": "mentor"}],
        tags=["mentor", "gratitude"]
    ))

    # 48
    events.append(ev(
        "rel.friend_celebration.v1", "relationship", 20, 68,
        "Tin vui từ người bạn thân",
        "{{friend.name}} vừa đạt được một cột mốc quan trọng trong công việc và mời nhóm bạn họp mặt chia vui.",
        [
            ch("celebrate_warmly", "Đến chung vui hết mình và gửi lời chúc chân thành", [
                rd("friend", "closeness", 8), sd("mood", 7), sd("social", 4)
            ]),
            ch("help_organize", "Phụ chuẩn bị góc tiệc nhỏ cho thật chu đáo", [
                rd("friend", "trust", 8), sd("belonging", 5)
            ])
        ],
        actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["friendship", "celebration"]
    ))

    # 49
    events.append(ev(
        "rel.golden_gathering.v1", "relationship", 58, 79,
        "Buổi họp mặt những người bạn nhiều thập kỷ",
        "Hầu hết mọi người đều đã đi qua nhiều thăng trầm. Cả nhóm hẹn nhau ngồi dưới tán cây Công viên xanh ôn lại tuổi trẻ.",
        [
            ch("share_memories", "Mở lại nhật ký cũ và cười vang bên những kỷ niệm đẹp", [
                sd("mood", 10), sd("belonging", 10), {"type": "grantAchievement", "key": "lifelong_bonds"}
            ]),
            ch("plan_walk_club", "Lập nhóm đi bộ buổi sáng giữ sức khỏe cùng nhau", [
                sd("health", 8), sd("social", 6)
            ])
        ],
        max_occ=2, tags=["relationship", "later_life"]
    ))

    # =========================================================================
    # GROUP 5: FINANCE & LIVING (8 events)
    # =========================================================================
    # 50
    events.append(ev(
        "home.family_budget.v1", "finance", 6, 20,
        "Ống tiết kiệm cuối tuần",
        "Gia đình tặng thêm 60.000 ₫ tiền thưởng vì {{player.name}} giữ góc học tập gọn gàng suốt tháng qua.",
        [
            ch("save_all", "Cất toàn bộ vào quỹ tiết kiệm cá nhân", [
                md(60000, "Tiền thưởng gia đình — tiết kiệm"), sd("caution", 4), flag("habit_saving")
            ]),
            ch("buy_art_kit", "Nhận thưởng và đầu tư ngay 40.000 ₫ vào bộ vẽ", [
                md(20000, "Tiền thưởng sau khi mua bộ vẽ"), sd("creativity", 5), sd("mood", 4)
            ])
        ],
        tags=["finance", "family", "saving"]
    ))

    # 51
    events.append(ev(
        "finance.book_fair.v1", "finance", 6, 80,
        "Hội sách nhỏ tại quảng trường",
        "Cuối tuần này quảng trường dựng vài gian hàng sách cũ và sách kỹ năng với giá rất dễ chịu.",
        [
            ch("buy_bundle", "Mua bộ sách kỹ năng giá 70.000 ₫", [
                md(-70000, "Mua bộ sách tại hội sách khu phố"), sd("knowledge", 5), sd("careerSkill", 3)
            ], {"type": "cashAtLeast", "value": 70000}, "Cần 70.000 ₫."),
            ch("exchange_book", "Trao đổi một cuốn sách cũ miễn phí với hàng xóm", [
                sd("social", 3), sd("knowledge", 2)
            ])
        ],
        tags=["finance", "reading"]
    ))

    # 52
    events.append(ev(
        "finance.emergency_fund.v1", "finance", 18, 65,
        "Lập kế hoạch quỹ dự phòng",
        "Chi phí sinh hoạt khu phố biến động nhẹ theo mùa. Bạn cân nhắc cách phân bổ ngân sách quý này.",
        [
            ch("build_buffer", "Cắt giảm chi tiêu không cần thiết, để dành thêm quỹ dự phòng", [
                md(400000, "Tiết kiệm chi tiêu thông minh trong quý"), sd("caution", 6), flag("has_emergency_fund")
            ]),
            ch("invest_health", "Chi 200.000 ₫ nâng cấp góc sinh hoạt và khám sức khỏe định kỳ", [
                md(-200000, "Chăm sóc sức khỏe và góc sống"), sd("health", 8), sd("mood", 5)
            ], {"type": "cashAtLeast", "value": 200000}, "Cần 200.000 ₫.")
        ],
        tags=["finance", "planning"]
    ))

    # 53
    events.append(ev(
        "finance.bike_repair.v1", "finance", 14, 65,
        "Chiếc xe đạp cần bảo dưỡng",
        "Chiếc xe đạp đi học/đi làm quen thuộc bị kêu xích và mòn lốp, cần sửa để đi lại an toàn.",
        [
            ch("pro_service", "Đem ra tiệm bảo dưỡng toàn bộ (180.000 ₫)", [
                md(-180000, "Bảo dưỡng xe đạp"), sd("caution", 3), sd("health", 3)
            ], {"type": "cashAtLeast", "value": 180000}, "Cần 180.000 ₫."),
            ch("diy_fix", "Tự mượn đồ nghề tra dầu và chỉnh lại ở nhà", [
                sd("careerSkill", 3), sd("persistence", 3), sd("energy", -6)
            ])
        ],
        tags=["finance", "daily"]
    ))

    # 54
    events.append(ev(
        "finance.home_desk_upgrade.v1", "finance", 18, 60,
        "Nâng cấp góc làm việc tại nhà",
        "Một chiếc ghế công thái học và đèn đọc sách dịu mắt đang giảm giá tại cửa hàng khu phố.",
        [
            ch("buy_ergonomic", "Đầu tư 800.000 ₫ bảo vệ sức khỏe lâu dài", [
                md(-800000, "Nâng cấp bàn ghế học tập/làm việc"),
                sd("health", 7), sd("energy", 8), sd("careerSkill", 3)
            ], {"type": "cashAtLeast", "value": 800000}, "Cần 800.000 ₫."),
            ch("rearrange_free", "Sắp xếp lại bàn gần cửa sổ đón ánh sáng tự nhiên", [
                sd("mood", 5), sd("creativity", 3)
            ])
        ],
        tags=["finance", "home"]
    ))

    # 55
    events.append(ev(
        "finance.co_op_fund.v1", "finance", 24, 65,
        "Quỹ tiết kiệm hợp tác khu phố",
        "Nhóm cư dân lập quỹ đóng góp minh bạch để cùng mua sắm thiết bị chung (máy chiếu, dụng cụ làm vườn).",
        [
            ch("contribute_coop", "Đóng góp 350.000 ₫ làm thành viên sáng lập", [
                md(-350000, "Đóng góp quỹ dụng cụ chung khu phố"),
                sd("belonging", 7), sd("reputation", 6)
            ], {"type": "cashAtLeast", "value": 350000}, "Cần 350.000 ₫."),
            ch("contribute_time", "Góp công quản lý lịch mượn đồ minh bạch", [
                sd("reputation", 5), sd("social", 4)
            ])
        ],
        tags=["finance", "community"]
    ))

    # 56
    events.append(ev(
        "finance.tax_budget_review.v1", "finance", 25, 70,
        "Tổng kết sổ thu chi cuối năm",
        "Nhìn lại từng dòng trong sổ tài chính giúp {{player.name}} hiểu rõ khoản nào thực sự mang lại giá trị.",
        [
            ch("optimize_plan", "Tối ưu kế hoạch chi tiêu cho năm mới", [
                sd("caution", 5), sd("knowledge", 3), md(500000, "Khoản hoàn dư tiết kiệm cuối năm")
            ]),
            ch("gift_community", "Trích 300.000 ₫ tặng sách cho thư viện thiếu nhi", [
                md(-300000, "Tặng sách cho thư viện cộng đồng"),
                sd("belonging", 8), sd("mood", 8), sd("reputation", 6)
            ], {"type": "cashAtLeast", "value": 300000}, "Cần 300.000 ₫.")
        ],
        tags=["finance", "reflection"]
    ))

    # 57
    events.append(ev(
        "finance.retirement_plan.v1", "finance", 50, 72,
        "Chuẩn bị nhịp sống an nhàn tuổi hưu",
        "Bạn bắt đầu lên kế hoạch cho những năm tháng sau 60 tuổi với thời gian dành cho sở thích và cộng đồng.",
        [
            ch("steady_savings", "Cơ cấu quỹ dự phòng an toàn cho tuổi nghỉ hưu", [
                sd("caution", 7), sd("mood", 6), flag("retirement_ready")
            ]),
            ch("creative_retirement", "Lập danh sách những dự án nghệ thuật muốn tự do theo đuổi", [
                sd("creativity", 7), sd("mood", 8)
            ])
        ],
        max_occ=1, tags=["finance", "later_life"]
    ))

    # =========================================================================
    # GROUP 6: HOBBY & COMMUNITY (8 events)
    # =========================================================================
    # 58
    events.append(ev(
        "park.community_garden.v1", "community", 6, 80,
        "Ngày trồng cây ở công viên",
        "Khu phố tổ chức buổi trồng thêm bồn hoa tại Công viên xanh. {{friend.name}} đang chuẩn bị bình tưới và rủ bạn tham gia.",
        [
            ch("plant_trees", "Cùng mọi người trồng hoa và dọn lối đi", [
                sd("belonging", 5), sd("health", 3), sd("energy", -6),
                rd("friend", "closeness", 5), mem("planted_park_garden", "friend", 70, 55)
            ]),
            ch("donate_seeds", "Góp 30.000 ₫ mua thêm hạt giống hoa", [
                md(-30000, "Đóng góp hạt giống cho công viên khu phố"),
                sd("reputation", 5), sd("belonging", 4)
            ], {"type": "cashAtLeast", "value": 30000}, "Cần 30.000 ₫."),
            ch("watch_peacefully", "Đi dạo ngắm công viên một vòng rồi về", [
                sd("mood", 4), sd("energy", 4)
            ])
        ],
        actors=[{"slot": "friend", "relationship": "friend"}],
        tags=["community", "park", "planted_park_garden"]
    ))

    # 59
    events.append(ev(
        "neighborhood.rainy_afternoon.v1", "hobby", 6, 80,
        "Buổi chiều mưa rào Phường Nắng Mới",
        "Một cơn mưa rào bất chợt làm dịu không khí cả khu phố. Mùi đất ẩm và tiếng mưa rơi bên hiên nhà khiến nhịp sống chậm lại.",
        [
            ch("write_journal", "Ngồi bên cửa sổ viết vài dòng suy nghĩ vào nhật ký", [
                sd("mood", 5), sd("creativity", 2),
                {"type": "journalEntry", "title": "Chiều mưa bên hiên nhà", "text": "Tiếng mưa rơi đều giúp mình nhìn rõ hơn những điều mình trân trọng trong khu phố."}
            ]),
            ch("rest_warm", "Pha một ly trà ấm và nghỉ ngơi trọn buổi chiều", [
                sd("energy", 12), sd("health", 2)
            ])
        ],
        tags=["cozy", "reflection"]
    ))

    # 60
    events.append(ev(
        "hobby.acoustic_evening.v1", "hobby", 12, 75,
        "Đêm nhạc mộc tại quảng trường",
        "Ánh đèn vàng bật sáng quanh quảng trường, vài bạn trẻ mang đàn guitar chơi những giai điệu nhẹ nhàng.",
        [
            ch("play_song", "Mạnh dạn góp vui một bản nhạc quen thuộc", [
                sd("creativity", 6), sd("social", 5), sd("mood", 6)
            ]),
            ch("enjoy_music", "Ngồi thưởng thức cùng hàng xóm trong làn gió mát", [
                sd("mood", 7), sd("energy", 6)
            ])
        ],
        tags=["hobby", "music"]
    ))

    # 61
    events.append(ev(
        "hobby.urban_sketching.v1", "hobby", 10, 78,
        "Buổi ký họa góc phố cũ",
        "Nhóm yêu thích mỹ thuật rủ nhau mang sổ vẽ ghi lại những mái ngói và hàng cây quen thuộc của khu phố.",
        [
            ch("sketch_plaza", "Ký họa Quảng trường và tặng lại bản vẽ cho thư viện", [
                sd("creativity", 7), sd("reputation", 4), sd("mood", 5)
            ]),
            ch("walk_and_chat", "Đi cùng nhóm để ngắm nhìn khu phố kỹ hơn", [
                sd("openness", 4), sd("health", 3)
            ])
        ],
        tags=["hobby", "art"]
    ))

    # 62
    events.append(ev(
        "hobby.balcony_herbs.v1", "hobby", 14, 80,
        "Vườn rau thơm nhỏ bên cửa sổ",
        "Chú Tùng tặng bạn mấy bầu cây bạc hà, húng quế và hướng dẫn cách chăm bằng nước vo gạo.",
        [
            ch("tend_daily", "Chăm chút từng chậu cây xanh mỗi sáng", [
                sd("mood", 6), sd("health", 4), sd("persistence", 3)
            ]),
            ch("share_sprouts", "Chiết thêm nhánh nhỏ tặng lại hàng xóm", [
                sd("belonging", 6), sd("social", 4)
            ])
        ],
        tags=["hobby", "gardening"]
    ))

    # 63
    events.append(ev(
        "community.cleanup_sunday.v1", "community", 10, 75,
        "Chủ nhật xanh dọn sạch lối đi",
        "Cả khu phố cùng nhau thu gom rác tái chế và sơn lại vạch kẻ đường quanh trường học.",
        [
            ch("lead_sorting", "Phụ trách phân loại rác tái chế và hướng dẫn các em nhỏ", [
                sd("belonging", 7), sd("reputation", 5), sd("energy", -8)
            ]),
            ch("join_sweep", "Tham gia quét dọn đoạn đường trước cửa nhà", [
                sd("health", 4), sd("belonging", 4)
            ])
        ],
        tags=["community", "eco"]
    ))

    # 64
    events.append(ev(
        "community.book_swap_box.v1", "community", 14, 80,
        "Tủ sách miễn phí ở công viên",
        "Khu phố vừa đặt một tủ gỗ nhỏ 'Lấy một cuốn — Góp một cuốn' ngay lối vào Công viên xanh.",
        [
            ch("donate_fav", "Đặt cuốn sách mình yêu thích kèm tờ ghi chú nhỏ bên trong", [
                sd("belonging", 6), sd("mood", 6), mem("shared_favorite_book", None, 80, 60)
            ]),
            ch("pick_new", "Chọn một cuốn sách lạ để mở rộng góc nhìn", [
                sd("curiosity", 5), sd("knowledge", 3)
            ])
        ],
        tags=["community", "reading"]
    ))

    # 65
    events.append(ev(
        "community.lantern_festival.v1", "community", 6, 80,
        "Đêm hội đèn lồng mùa thu",
        "Quảng trường rực rỡ hàng trăm chiếc đèn lồng giấy thủ công, trẻ nhỏ rước đèn khắp các con đường.",
        [
            ch("craft_lantern", "Tự làm đèn lồng giấy tặng các bạn nhỏ trong xóm", [
                sd("creativity", 5), sd("belonging", 6), sd("mood", 7)
            ]),
            ch("stroll_lights", "Đi dạo ngắm phố phường lung linh ánh đèn", [
                sd("mood", 8), sd("energy", 4)
            ])
        ],
        tags=["community", "festival"]
    ))

    # =========================================================================
    # GROUP 7: WORLD, STAGE TRANSITIONS & LATER LIFE (5 events)
    # =========================================================================
    # 66
    events.append(ev(
        "world.new_training_center.v1", "world", 16, 65,
        "Trung tâm đào tạo kỹ năng mới khai trương",
        "Thành phố vừa đầu tư một trung tâm công nghệ & sáng tạo cộng đồng ngay gần khu phố, mở ra nhiều lớp thực hành.",
        [
            ch("register_member", "Đăng ký thẻ thành viên sớm để tiếp cận xưởng thực hành", [
                sd("careerSkill", 6), sd("knowledge", 5), sd("openness", 4),
                {"type": "unlockOpportunity", "key": "city_maker_hub", "title": "Thành viên Xưởng Sáng Tạo", "category": "career"}
            ]),
            ch("visit_opening", "Ghé dự lễ khai trương xem các gian hàng giới thiệu", [
                sd("curiosity", 5), sd("social", 4)
            ])
        ],
        max_occ=1, tags=["world", "opportunity"]
    ))

    # 67
    events.append(ev(
        "world.green_transit.v1", "world", 18, 75,
        "Khu phố mở làn đường xe đạp xanh",
        "Chính quyền địa phương trồng thêm hàng cây dọc đại lộ chính và mở làn xe đạp an toàn nối liền công viên tới thư viện.",
        [
            ch("cycle_commute", "Chuyển sang đạp xe mỗi ngày để rèn sức khỏe", [
                sd("health", 8), sd("mood", 6), sd("belonging", 4)
            ]),
            ch("celebrate_launch", "Tham gia đoàn đạp xe diễu hành ngày khánh thành", [
                sd("social", 5), sd("belonging", 6)
            ])
        ],
        max_occ=1, tags=["world", "eco"]
    ))

    # 68
    events.append(ev(
        "transition.turning_thirty.v1", "world", 30, 32,
        "Cột mốc tuổi 30 — Nhìn lại và bước tiếp",
        "Bước sang tuổi 30, {{player.name}} đã tích lũy không ít trải nghiệm. Đây là lúc định hình điều bạn thực sự muốn ưu tiên trong thập kỷ tới.",
        [
            ch("focus_craft", "Đào sâu chuyên môn và tạo ra những công trình có giá trị lâu dài", [
                sd("careerSkill", 6), sd("persistence", 6), sd("reputation", 4)
            ]),
            ch("focus_people", "Ưu tiên gia đình, bạn bè và đóng góp cho cộng đồng quanh mình", [
                sd("belonging", 8), sd("mood", 8), sd("social", 5)
            ])
        ],
        weight=40, max_occ=1, prio="high", tags=["world", "milestone"]
    ))

    # 69
    events.append(ev(
        "transition.golden_reflection.v1", "world", 65, 79,
        "Hồi tưởng dưới mái hiên nắng chiều",
        "Ở tuổi xế chiều bình yên, {{player.name}} mở lại những trang nhật ký từ năm 6 tuổi và thấy rõ từng lựa chọn nhỏ đã dệt nên cả cuộc đời.",
        [
            ch("compile_stories", "Biên soạn lại các câu chuyện đẹp để chia sẻ với thế hệ trẻ khu phố", [
                sd("mood", 10), sd("belonging", 8), sd("reputation", 6),
                {"type": "grantAchievement", "key": "storyteller_of_life"}
            ]),
            ch("peaceful_tea", "Thưởng thức tách trà ấm và tận hưởng từng ngày hiện tại", [
                sd("health", 6), sd("mood", 10), sd("energy", 8)
            ])
        ],
        weight=35, max_occ=1, prio="high", tags=["world", "later_life", "milestone"]
    ))

    # 70. Guaranteed non-deadlocking fallback event (GDD Section 6.2)
    events.append(ev(
        "general.peaceful_quarter.v1", "world", 6, 80,
        "Nhịp sống thường ngày",
        "Quý này khu phố diễn ra êm đềm. {{player.name}} có thể chọn tập trung rèn luyện bản thân hoặc dành thời gian kết nối với xung quanh.",
        [
            ch("focus_self", "Dành thời gian rèn luyện sự kiên trì và đọc sách", [
                sd("knowledge", 2), sd("persistence", 2)
            ]),
            ch("relax_walk", "Đi dạo quanh khu phố và giữ tinh thần thoải mái", [
                sd("mood", 4), sd("energy", 6)
            ])
        ],
        weight=5, cd=0, max_occ=0, prio="fallback", mandatory=False,
        tags=["fallback", "daily"]
    ))

    assert len(events) == 70, f"Expected exactly 70 M2 events, got {len(events)}"
    return events


def main():
    events = build_all_70_events()
    with open(OUT_PATH, "w", encoding="utf-8") as f:
        json.dump(events, f, indent=2, ensure_ascii=False)
    print(f"Wrote {len(events)} handcrafted Vietnamese M2 events to {OUT_PATH}")


if __name__ == "__main__":
    main()
