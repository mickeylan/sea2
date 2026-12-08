using System;
using System.Collections.Generic;

namespace Sea2.Prototype
{
    // The seven attributes the original selection screen prints, in the order
    // the original draws them (candidate record +0x1c..+0x22).
    //
    // Label pairing follows the research report's static layout interpretation
    // (MAIN.EXE linear 0x2637a and 0x26439). Cursor escape semantics are still
    // unresolved; tests of these constants do not independently prove pairing.
    public enum CharacterStat
    {
        Command = 0,       // 統禦力
        Seamanship = 1,    // 航海術
        Knowledge = 2,     // 知識
        Intuition = 3,     // 直覺
        Courage = 4,       // 勇氣
        Swordsmanship = 5,  // 劍術
        Charm = 6          // 魅力
    }

    // Transcribed from the original game's own bitmap font, never from a
    // published translation or from a Unicode codec. Traditional is provenance,
    // Simplified is a derived display column. No runtime dependency on original
    // executables, fonts, resources, or actual saves.
    public sealed class OriginalText
    {
        public readonly string Id, Traditional, Simplified, Source;
        // The original glyph codes behind this text, two bytes each, exactly as
        // they occur in the source resource. Keeping them makes every string
        // checkable against the original bytes instead of against a translation.
        public readonly string GlyphCodes;
        internal OriginalText(string id, string traditional, string simplified, string source, string glyphCodes)
        {
            Id = id; Traditional = traditional; Simplified = simplified;
            Source = source; GlyphCodes = glyphCodes;
        }
    }

    public sealed class OriginalCharacter
    {
        public readonly int Slot, Age, LocationIndex, ProfileMessageId, Rank;
        // Legacy field names retained for existing consumers. Index/id are
        // actually the skill selector and DS string pointer, NOT KAO identity.
        public readonly int PortraitIndex, PortraitResourceId, PortraitX, PortraitY;
        public readonly OriginalText Name, Profile, Skill;
        private readonly byte[] attributes;
        internal OriginalCharacter(int slot, int age, int location, int rank,
            int portraitIndex, int portraitResourceId, int portraitX, int portraitY,
            OriginalText name, OriginalText profile, OriginalText skill, byte[] rawAttributes)
        {
            Slot = slot; Age = age; LocationIndex = location; ProfileMessageId = 50 + slot;
            Rank = rank;
            PortraitIndex = portraitIndex; PortraitResourceId = portraitResourceId;
            PortraitX = portraitX; PortraitY = portraitY;
            Name = name; Profile = profile; Skill = skill; attributes = (byte[])rawAttributes.Clone();
        }

        // The attribute values shown on the original selection screen. Whether a
        // later step re-rolls them before the voyage starts is not proven.
        public byte TemplateAttribute(int index) { return attributes[index]; }
        public byte Attribute(CharacterStat stat) { return attributes[(int)stat]; }
    }

    // User-authorized manual input, NOT an emulation of the original keyboard.
    // Drafts never mutate source templates; blank fields retain their initial value.
    public sealed class ManualNameEntry
    {
        public const int MaxElements = 6;
        private readonly string initialGiven, initialSurname;
        private string reviewedGiven, reviewedSurname;
        public string Given, Surname;
        public bool Reviewing { get; private set; }
        public bool Accepted { get; private set; }
        public string FullName { get { return (reviewedGiven ?? initialGiven)
            + OriginalFrontEnd.SimplifiedNameSeparator + (reviewedSurname ?? initialSurname); } }

        public ManualNameEntry(string fullName)
        {
            if (fullName == null) throw new ArgumentNullException("fullName");
            string[] parts = fullName.Split(new[] { OriginalFrontEnd.SimplifiedNameSeparator }, StringSplitOptions.None);
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
                throw new ArgumentException("A given name and surname are required.", "fullName");
            Given = initialGiven = parts[0];
            Surname = initialSurname = parts[1];
        }

        private static bool TryField(string draft, string initial, out string result)
        {
            result = string.IsNullOrWhiteSpace(draft) ? initial : draft.Trim();
            if (draft != null)
                foreach (char c in draft)
                    if (char.IsControl(c) || c == '\u2028' || c == '\u2029') return false;
            // Engineering Unicode policy, not the original byte codec or length ABI.
            for (int i = 0; i < result.Length; i++)
            {
                if (char.IsControl(result[i]) || result[i] == '\u2028' || result[i] == '\u2029'
                    || result[i] == '\u00b7' || result[i] == '\u30fb') return false;
                if (char.IsHighSurrogate(result[i]))
                {
                    if (i + 1 >= result.Length || !char.IsLowSurrogate(result[++i])) return false;
                }
                else if (char.IsLowSurrogate(result[i])) return false;
            }
            return new System.Globalization.StringInfo(result).LengthInTextElements <= MaxElements;
        }

        public bool TryReview()
        {
            if (Reviewing || Accepted) return false;
            string given, surname;
            if (!TryField(Given, initialGiven, out given) || !TryField(Surname, initialSurname, out surname)) return false;
            reviewedGiven = given; reviewedSurname = surname;
            Reviewing = true;
            return true;
        }

        public bool Confirm()
        {
            if (!Reviewing || Accepted) return false;
            Reviewing = false; Accepted = true;
            return true;
        }

        public void Cancel()
        {
            if (Accepted) return;
            Given = initialGiven; Surname = initialSurname;
            reviewedGiven = reviewedSurname = null;
            Reviewing = false;
        }
    }

    public enum NewGameInitializationState { Uninitialized }

    // Selection/naming handoff only, NOT a runtime character or a started voyage.
    // Deliberately carries no template attributes, location, calendar or world.
    public sealed class NewGameRequest
    {
        public readonly int CharacterSlot;
        public readonly string GivenName, Surname;
        public string FullName { get { return GivenName + OriginalFrontEnd.SimplifiedNameSeparator + Surname; } }
        public NewGameInitializationState InitializationState
        { get { return NewGameInitializationState.Uninitialized; } }

        public NewGameRequest(int characterSlot, ManualNameEntry acceptedName)
        {
            if (characterSlot < 0 || characterSlot >= OriginalFrontEnd.CharacterCount)
                throw new ArgumentOutOfRangeException("characterSlot");
            if (acceptedName == null) throw new ArgumentNullException("acceptedName");
            if (!acceptedName.Accepted)
                throw new ArgumentException("Final name confirmation is required.", "acceptedName");
            // FullName comes from the reviewed snapshot, never the mutable draft.
            string[] parts = acceptedName.FullName.Split(
                new[] { OriginalFrontEnd.SimplifiedNameSeparator }, StringSplitOptions.None);
            CharacterSlot = characterSlot; GivenName = parts[0]; Surname = parts[1];
        }
    }

    public static class OriginalFrontEnd
    {
        public const string Continue = "original.menu.continue";
        public const string NewVoyage = "original.menu.new_voyage";
        public const string Environment = "original.menu.environment";
        public const string Exit = "original.menu.exit";
        // 年齡 is the row heading of the first attribute row; the value is
        // printed next to it and followed by 歲.
        public const string Age = "original.character.age";
        public const string AgeUnit = "original.character.age_unit";
        // 技能 is the group heading of the third attribute row, not a statistic.
        public const string SkillHeading = "original.character.skills";
        public const string RenamePrompt = "original.character.rename";
        public const string ConfirmPrompt = "original.character.confirm";

        // MESSAGE.DAT 0x3a6 is the name template: "%s" + glyph 0x8135 + "%s".
        // Glyph 0x8135 is the original's centred middle dot, so the original
        // separates the given name from the family name with a middle dot.
        // Separate the research transcription from normalized Simplified UI.
        public const string NameSeparator = "・";
        public const string SimplifiedNameSeparator = "·";
        private const string SeparatorGlyph = "8135";

        private static readonly Dictionary<string, OriginalText> entries =
            new Dictionary<string, OriginalText>(StringComparer.Ordinal);
        private static OriginalText Entry(string id, string traditional, string simplified,
            string source, string glyphCodes)
        {
            OriginalText entry = new OriginalText(id, traditional, simplified, source, glyphCodes);
            entries.Add(id, entry);
            return entry;
        }

        // The original glyph codes of the six candidate names and biographies,
        // read from the resources rather than retyped.
        private static readonly string[] givenCodes = {
            "99fb a994", "93a5 9bd5 a0de 9af3", "a280 94ab",
            "9b64 a076 9bd5", "93f5 9a35 a6e0", "9880 ae31"
        };
        private static readonly string[] surnameCodes = {
            "97cd a474 a580", "94e3 ae31 9ca2", "a076 a649 a9be 9772",
            "99a7 969a a076", "9da9 9a81", "a5c3 a076 9bd5"
        };
        private static readonly string[] profileCodes = {
            "a3b8 a18c 9377 934d 94a0 8134 a3b8 a18c 9377 9ea1 944c 92fb aab9 97fa a9b4 92cc 8134 99b2 9ff1 95c5 a077 a183 a076 9bd5 8135 99fb a994 937a 9d6b 94d3 a1cd a441 9381 99cb 97fa 98a2 a9f1 9b34 8134",
            "94e8 9bdc 9377 92a8 8131 99f7 a8a0 92cb 9bbf a0f8 8134 93f0 9796 9491 97fa 9ad6 9ad6 96ce 9dc4 92a8 9f88 9f4d a3b8 a18c 9377 92a8 a9ba 9e5a 8131 9e4f 96f9 9db6 a3ef 8131 a0f4 a636 99b2 938d 9aae 9fdd 92f1 8134",
            "9a57 9d6b 92a8 8131 92ca 9a57 98f3 9d6b ac98 92c8 a4b5 944c ac39 8134 9dd8 96be 94eb 9549 82a8 9381 97fa 9d90 9390 8131 99b2 98f3 9d6b 97fa a0f4 9b43 9ed9 abfd 9649 9dd3 9ef2 a1e8 8131 9389 a4d6 938a 94e8 9bdc 9377 adaf a1e8 8134",
            "9f32 ae31 92a8 8131 9483 9ea0 a8cf 9b34 8134 96be 9490 9344 9483 a4b6 a5fa 9531 9b34 9e52 a580 93a5 9bd5 97fa 96e6 9cb9 8131 99b2 a0ea 9399 9fb1 a5b3 a79e 97fa 9381 99cb 9483 a4b6 94d3 aabe a441 9381 99cb 8134",
            "a399 92ca 9549 92a8 8131 9348 93ec 97fa 98a2 a9f1 9b34 8134 93f0 9796 9ace 996e 9d4e 92a8 97fa 9374 a9b4 9c31 9ea7 8131 99b2 92a6 ab85 9e6e a242 9d43 8131 96be 9547 92a8 96e6 9cb9 93a9 9dd7 a9f1 8134",
            "9444 a076 ae31 92a8 8131 98a2 a9f1 9d4e 92a8 8134 9db6 92d0 a0d1 968e a0d1 a88b 8131 a7ab 9a50 a769 9aad 8131 93f0 9796 9cfa a0d2 97fa a931 a2c3 9db4 96ae 92a0 9ce8 9d4e 9ef2 8131 9db6 94d3 acb4 a182 94a8 99b2 a69f a378 9fed 9c6d 97fa a1f3 9356 9668 92b7 9c8d 9bbf 92e5 a3fa 8134"
        };

        private static readonly OriginalText[] menu = {
            Entry(Continue, "繼續航海進度", "继续航海进度", "MENU.DAT group 0x38 item 0", ""),
            Entry(NewVoyage, "開始新航海", "开始新航海", "MENU.DAT group 0x38 item 1", ""),
            Entry(Environment, "環境設定", "环境设定", "MENU.DAT group 0x38 item 2", ""),
            Entry(Exit, "結束遊戲", "结束游戏", "MENU.DAT group 0x38 item 3", "")
        };

        // 年齡統禦力航海術 / 知識直覺 / 技能勇氣劍術 / 魅力, split into the
        // headings and the seven statistics.
        private static readonly OriginalText ageHeading =
            Entry(Age, "年齡", "年龄", "MESSAGE.DAT 0x3a7 characters 1-2", "94a0 ade0");
        private static readonly OriginalText ageUnit =
            Entry(AgeUnit, "歲", "岁", "MESSAGE.DAT 0x3ab character 1", "a2d8");
        private static readonly OriginalText skillHeading =
            Entry(SkillHeading, "技能", "技能", "MESSAGE.DAT 0x3a9 characters 1-2", "95bf 9c85");
        private static readonly OriginalText renamePrompt =
            Entry(RenamePrompt, "請重新取名．如果不更換新名，請選擇結束．",
                "请重新取名。如果不更换新名，请选择结束。", "MESSAGE.DAT 0x3ac",
                "a7f8 9a8d a2ba 96bc 9474 8134 9492 97a9 92e1 95d4 a06c a2ba 9474 8131 a7f8 a9d8 a8e4 a14e 95d5 8134");

        private static readonly OriginalText confirmPrompt =
            Entry(ConfirmPrompt, "可以了嗎？", "可以了吗？", "MESSAGE.DAT 0x3b3;1.PAT direct visual transcription",
                "93aa 9389 92a6 a259 8138");

        // Bounded fullwidth cursor model: raw MESSAGE50..55 has no controls.
        // Not a complete indirect-callback audit or localized-text reflow model.
        public static int ConfirmationY(int slot)
        {
            int x = 34, y = 160;
            int glyphs = Character(slot).Profile.GlyphCodes.Split(' ').Length;
            for (int i = 0; i < glyphs; i++)
            {
                x += 2;
                if (x > 73) { x = 32; y += 16; }
            }
            return y + (x == 32 ? 0 : 24);
        }

        // The seven statistic labels, in the order the original draws them.
        private static readonly OriginalText[] statLabels = {
            Entry("original.stat.command", "統禦力", "统御力",
                "MESSAGE.DAT 0x3a7 characters 3-5", "9ed2 a973 92af"),
            Entry("original.stat.seamanship", "航海術", "航海术",
                "MESSAGE.DAT 0x3a7 characters 6-8", "9c8d 9bbf 9f4a"),
            Entry("original.stat.knowledge", "知識", "知识",
                "MESSAGE.DAT 0x3a8 characters 1-2", "9830 acfb"),
            Entry("original.stat.intuition", "直覺", "直觉",
                "MESSAGE.DAT 0x3a8 characters 3-4", "97fd adbb"),
            Entry("original.stat.courage", "勇氣", "勇气",
                "MESSAGE.DAT 0x3a9 characters 3-4", "98ac 9bb3"),
            Entry("original.stat.swordsmanship", "劍術", "剑术",
                "MESSAGE.DAT 0x3a9 characters 5-6", "a6ac 9f4a"),
            Entry("original.stat.charm", "魅力", "魅力",
                "MESSAGE.DAT 0x3aa characters 1-2", "a8a3 92af")
        };

        // MAIN26471 positions the skill text at column44,Y128. a374 maps
        // six slots through 8ec's DS pointers. Original 1.PAT glyphs were
        // statically decoded and visually transcribed; no profession inferred.
        private static readonly OriginalText[] skills = {
            Entry("original.skill.survey", "測量", "测量", "MAIN.EXE DS:620 via DS:a374/8ec; 1.PAT", "a0c0 a1d7"),
            Entry("original.skill.cartography", "地圖製作", "地图制作", "MAIN.EXE DS:625 via DS:a374/8ec; 1.PAT", "9483 a4b6 a5fa 9531"),
            Entry("original.skill.gunnery", "砲術", "炮术", "MAIN.EXE DS:634 via DS:a374/8ec; 1.PAT", "9c37 9f4a"),
            Entry("original.skill.accounting", "會計", "会计", "MAIN.EXE DS:639 via DS:a374/8ec; 1.PAT", "a2c3 9a6f"),
            Entry("original.skill.negotiation", "交涉", "交涉", "MAIN.EXE DS:644 via DS:a374/8ec; 1.PAT", "9437 9bc3")
        };

        private static readonly OriginalCharacter[] characters = {
            Character(0, 18, 0, 4, 644, 56, 184, "約翰", "法雷爾", "约翰", "法雷尔",
                "葡萄牙少年．葡萄牙現任公爵的親子．為尋找普萊斯特・約翰王國而週遊世界的冒險家．",
                "葡萄牙少年。葡萄牙现任公爵的亲子。为寻找普莱斯特·约翰王国而周游世界的冒险家。",
                new byte[] { 78,75,73,85,82,82,89 }),
            Character(1, 18, 10, 2, 634, 104, 280, "卡特琳娜", "艾蘭茨", "卡特琳娜", "艾兰茨",
                "西班牙人，紅髮女海盜．由於她的哥哥和情人都被葡萄牙人謀殺，棄官從賊，發誓為他們報仇．",
                "西班牙人，红发女海盗。由于她的哥哥和情人都被葡萄牙人谋杀，弃官从贼，发誓为他们报仇。",
                new byte[] { 80,79,65,52,86,92,95 }),
            Character(2, 25, 30, 2, 634, 184, 56, "奧托", "斯賓諾拉", "奥托", "斯宾诺拉",
                "英國人，大英帝國騎士團任職．接受亨利8世的密令，為帝國的發展組織私掠船隊，以對付西班牙艦隊．",
                "英国人，大英帝国骑士团任职。接受亨利8世的密令，为帝国的发展组织私掠船队，以对付西班牙舰队。",
                new byte[] { 92,72,61,43,88,86,82 }),
            Character(3, 23, 50, 1, 625, 280, 80, "恩斯特", "洛佩斯", "恩斯特", "洛佩斯",
                "荷蘭人，地理學家．受好友地圖製作家梅爾卡特的委託，為畫出最精確的世界地圖而環遊世界．",
                "荷兰人，地理学家。受好友地图制作家梅尔卡特的委托，为画出最精确的世界地图而环游世界。",
                new byte[] { 78,92,86,82,62,53,90 }),
            Character(4, 33, 40, 0, 620, 328, 256, "皮耶德", "康迪", "皮耶德", "康迪",
                "義大利人，天生的冒險家．由於原是商人的父親破產，為了還清債務，受別人委託去探險．",
                "义大利人，天生的冒险家。由于原是商人的父亲破产，为了还清债务，受别人委托去探险。",
                new byte[] { 84,80,75,87,53,61,81 }),
            Character(5, 19, 20, 3, 639, 512, 168, "阿蘭", "維斯特", "阿兰", "维斯特",
                "伊斯蘭人，冒險商人．從小無依無靠，窮苦潦倒，由於偶然的機會得到一隻商船，從而懷著成為億萬富翁的雄心走上航海之路．",
                "伊斯兰人，冒险商人。从小无依无靠，穷苦潦倒，由于偶然的机会得到一只商船，从而怀着成为亿万富翁的雄心走上航海之路。",
                new byte[] { 80,86,84,65,53,42,80 })
        };

        private static OriginalCharacter Character(int slot, int age, int location,
            int portraitIndex, int portraitResourceId, int portraitX, int portraitY,
            string traditionalGiven, string traditionalSurname,
            string simplifiedGiven, string simplifiedSurname,
            string traditionalProfile, string simplifiedProfile, byte[] attributes)
        {
            string prefix = "original.character." + slot;
            // The original name is the 0x3a6 template: given, glyph 0x8135, family.
            OriginalText name = Entry(prefix + ".name",
                traditionalGiven + NameSeparator + traditionalSurname,
                simplifiedGiven + SimplifiedNameSeparator + simplifiedSurname,
                "MAIN.EXE DS:0x12b6 + 50*" + slot + " (name +0/+0x0d) joined by MESSAGE.DAT 0x3a6",
                givenCodes[slot] + " " + SeparatorGlyph + " " + surnameCodes[slot]);
            OriginalText profile = Entry(prefix + ".profile", traditionalProfile, simplifiedProfile,
                "MESSAGE.DAT " + (50 + slot), profileCodes[slot]);
            // The rank is the position divided by ten in the original record.
            return new OriginalCharacter(slot, age, location, location / 10,
                portraitIndex, portraitResourceId, portraitX, portraitY,
                name, profile, skills[portraitIndex], attributes);
        }

        public static int MenuCount { get { return menu.Length; } }
        public static int CharacterCount { get { return characters.Length; } }
        public static int StatCount { get { return statLabels.Length; } }
        public static int SkillCount { get { return skills.Length; } }
        public static OriginalText Skill(int index) { return skills[index]; }
        public static OriginalText Menu(int index) { return menu[index]; }
        public static OriginalCharacter Character(int index) { return characters[index]; }
        public static OriginalText AttributeLabel(CharacterStat stat) { return statLabels[(int)stat]; }
        public static OriginalText AgeHeading { get { return ageHeading; } }
        public static OriginalText AgeUnitText { get { return ageUnit; } }
        public static OriginalText SkillHeadingText { get { return skillHeading; } }
        public static OriginalText RenamePromptText { get { return renamePrompt; } }
        public static OriginalText ConfirmPromptText { get { return confirmPrompt; } }
        public static bool TryGetSimplified(string id, out string value)
        {
            OriginalText entry;
            bool found = entries.TryGetValue(id, out entry);
            value = found ? entry.Simplified : null;
            return found;
        }
    }
}
