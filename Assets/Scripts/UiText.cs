using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sea2.Prototype
{
    // Stable semantic IDs: changing displayed wording must not change these values.
    public static class TextIds
    {
        public const string Title = "ui.title";
        public const string Harbor = "ui.area.harbor";
        public const string Sea = "ui.area.sea";
        public const string SupplyStatus = "ui.supply.status";
        public const string FillSupply = "ui.supply.fill";
        public const string Depart = "ui.depart.request";
        public const string DepartConfirm = "ui.depart.confirm";
        public const string Return = "ui.return.request";
        public const string ReturnConfirm = "ui.return.confirm";
        public const string Confirm = "ui.confirm";
        public const string Cancel = "ui.cancel";
        public const string SupplyRequired = "message.supply.required";
        public const string SupplyFilled = "message.supply.filled";
        public const string DockRequired = "message.dock.required";
        public const string ReturnPointRequired = "message.return_point.required";
        public const string MoveHelp = "ui.help.move";
        public const string PrototypeNotice = "ui.prototype.notice";
        public const string DayStatus = "ui.day.status";
        public const string PositionStatus = "ui.position.status";
        public const string Dock = "world.dock";
        public const string Occupant = "world.occupant";
        public const string Ready = "message.ready";
        public const string Blocked = "message.blocked";
        public const string Departed = "message.departed";
        public const string Arrived = "message.arrived";
        public const string NewDay = "message.new_day";
        public const string EmptySupply = "message.supply.empty";
        public const string SupplyRule = "ui.help.supply";
        public const string ActionHelp = "ui.help.action";
        public const string Reset = "ui.reset";
        public const string MenuTitle = "ui.front.title";
        public const string FrontNotice = "ui.front.notice";
        public const string SelectCharacter = "ui.front.select_character";
        public const string BackToMenu = "ui.front.back";
        public const string PreviewHarbor = "ui.front.preview_harbor";
        public const string UnimplementedLoad = "ui.front.load_pending";
        public const string UnimplementedSettings = "ui.front.settings_pending";
        public const string ExitConfirm = "ui.front.exit_confirm";
        public const string Captain = "ui.front.captain";
        public const string ReturnToSelection = "ui.front.return_selection";
        public const string PreviewConfirmation = "ui.front.preview_confirmation";
        public const string ConfirmationNotice = "ui.front.confirmation_notice";
        public const string RenamePending = "ui.front.rename_pending";
        public const string RenameTitle = "ui.front.rename.title";
        public const string GivenName = "ui.front.rename.given";
        public const string Surname = "ui.front.rename.surname";
        public const string RenameHelp = "ui.front.rename.help";
        public const string RenameInvalid = "ui.front.rename.invalid";
        public const string ReviewName = "ui.front.rename.review";
        public const string NewGamePending = "ui.front.newgame_pending";
        public const string OpeningPreviewTitle = "ui.opening_preview.title";
        public const string OpeningPreviewNotice = "ui.opening_preview.notice";
        public const string OpeningPreviewFinished = "ui.opening_preview.finished";
        public const string OpeningPreviewControls = "ui.opening_preview.controls";
    }

    // Plain C# only; deliberately independent of scenes and Unity lifecycle APIs.
    public sealed class UiText
    {
        public const string DefaultLanguage = "zh-CN";

        private static readonly Dictionary<string, string> Chinese =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { TextIds.Title, "一港一海最小原型" },
                { TextIds.Harbor, "港口" },
                { TextIds.Sea, "海上" },
                { TextIds.SupplyStatus, "补给：{0}/{1}" },
                { TextIds.FillSupply, "补满补给" },
                { TextIds.Depart, "请求出航" },
                { TextIds.DepartConfirm, "确认出航？" },
                { TextIds.Return, "请求返港" },
                { TextIds.ReturnConfirm, "确认返港？" },
                { TextIds.Confirm, "确认" },
                { TextIds.Cancel, "取消" },
                { TextIds.SupplyRequired, "请先在港口补给，再出航。" },
                { TextIds.SupplyFilled, "补给已补满。" },
                { TextIds.DockRequired, "请先靠近码头。" },
                { TextIds.ReturnPointRequired, "请先靠近返港标记。" },
                { TextIds.MoveHelp, "方向键或 WASD 移动。" },
                { TextIds.PrototypeNotice, "自制占位原型；玩法为原型自定规则，不代表原游戏规则。" },
                { TextIds.DayStatus, "第 {0} 天 · 日内航行 {1}/12 步" },
                { TextIds.PositionStatus, "坐标 ({0}, {1})" },
                { TextIds.Dock, "测试码头" },
                { TextIds.Occupant, "动态占位" },
                { TextIds.Ready, "到蓝色标记旁补给，然后出航。" },
                { TextIds.Blocked, "前方有障碍或已到地图边界。" },
                { TextIds.Departed, "已出航，消耗 1 补给。向北靠近港口标记可返港。" },
                { TextIds.Arrived, "已返港。可以补给后再次出航。" },
                { TextIds.NewDay, "航行进入新的一天，消耗 1 补给。" },
                { TextIds.EmptySupply, "补给耗尽：本原型仍允许移动返港，不模拟短缺损伤。" },
                { TextIds.SupplyRule, "原型规则：免费补满；出航扣 1；每航行 12 步扣 1。" },
                { TextIds.ActionHelp, "E：出航 / 返港　R：补给\n确认框：Enter 确认，Esc 取消" },
                { TextIds.Reset, "重置原型" },
                { TextIds.MenuTitle, "大航海时代Ⅱ" },
                { TextIds.FrontNotice, "地图、肖像、菜单、资料与确认框及是/否图来自原版静态资源，布局按绘制指令核对。简体字暂用系统字体，并非完整1:1；确认仅恢复条件键盘布局；取名按用户要求使用手工输入。菜单外围背景、动态色板、开场、音乐与完整开局待完成。下方为工程控件，数值为模板快照，属性标签配对仍待独立核实。" },
                { TextIds.SelectCharacter, "选择人物" },
                { TextIds.BackToMenu, "返回菜单" },
                { TextIds.PreviewHarbor, "进入技术验证港口（非原版开局）" },
                { TextIds.UnimplementedLoad, "读档尚未实现；不读取原版实际存档。" },
                { TextIds.UnimplementedSettings, "环境设定尚未实现；音乐对应与播放方式仍待核实。" },
                { TextIds.ExitConfirm, "结束游戏？" },
                { TextIds.Captain, "人物：{0}" },
                { TextIds.ReturnToSelection, "返回人物选择" },
                { TextIds.PreviewConfirmation, "查看原版确认（条件布局）" },
                { TextIds.ConfirmationNotice, "确认切片：按原键盘定位分支显示；方向键选择，Enter确定，Esc返回选人。是/否为原图，不重画按钮；动态指示与原鼠标定位待恢复。" },
                { TextIds.RenamePending, "历史取名待实现提示；现已改为手工输入，不复刻原版选字键盘。" },
                { TextIds.RenameTitle, "手工取名" },
                { TextIds.GivenName, "名字" },
                { TextIds.Surname, "姓氏" },
                { TextIds.RenameHelp, "可直接输入中文或英数；每项最多6个字符，留空保留当前值。确认后再核对姓名；取消不改名。此界面不复刻原版选字键盘。" },
                { TextIds.RenameInvalid, "每项最多6个字符；不能含换行、控制字符或姓名分隔点。请分别填写名字和姓氏。" },
                { TextIds.ReviewName, "确认使用姓名：{0}？" },
                { TextIds.NewGamePending, "姓名已确认，仅在本次运行中保留；原版后续开局尚未实现，此处暂停，不自动进入技术港，不改人物模板或存档。" },
                { TextIds.OpeningPreviewTitle, "开场片段预览 · 无声 · 非完整开场" },
                { TextIds.OpeningPreviewNotice, "原图与条件文件色表；展示显存布局，不代表原机显示起点或比例。工程时钟采用标称PIT频率，不含解码、输入与音频耗时；背景音乐尚未接入。" },
                { TextIds.OpeningPreviewFinished, "已还原片段预览结束；后续演出和背景音乐待完成。" },
                { TextIds.OpeningPreviewControls, "R：重播　Esc：关闭预览窗口（工程操作，非原版跳过流程）" }
            };

        private readonly Dictionary<string, Dictionary<string, string>> languages =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public UiText()
        {
            Language = DefaultLanguage;
        }

        // An unavailable language is allowed: lookup falls back to Chinese.
        public string Language { get; set; }

        // Copy the table so subsequent caller mutations cannot change UI text.
        // The built-in Chinese fallback remains authoritative and cannot be replaced.
        public void RegisterLanguage(string language, IDictionary<string, string> translations)
        {
            if (string.IsNullOrEmpty(language) || language.Trim().Length == 0)
            {
                throw new ArgumentException("A language code is required.", "language");
            }

            if (string.Equals(language, DefaultLanguage, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("The built-in fallback cannot be replaced.", "language");
            }

            if (translations == null)
            {
                throw new ArgumentNullException("translations");
            }

            languages[language] = new Dictionary<string, string>(translations, StringComparer.Ordinal);
        }

        public string Get(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A stable text ID is required.", "id");
            }

            string text;
            Dictionary<string, string> selected;
            if (!string.IsNullOrEmpty(Language)
                && languages.TryGetValue(Language, out selected)
                && selected.TryGetValue(id, out text)
                && !string.IsNullOrEmpty(text))
            {
                return text;
            }

            return TryGetFallback(id, out text) ? text : "[" + id + "]";
        }

        private static bool TryGetFallback(string id, out string text)
        {
            return Chinese.TryGetValue(id, out text) || OriginalFrontEnd.TryGetSimplified(id, out text);
        }

        // A malformed translated template also falls back to the Chinese template.
        // Invalid arguments for the fallback still throw, exposing a caller defect.
        public string Format(string id, params object[] arguments)
        {
            string template = Get(id);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, arguments);
            }
            catch (FormatException)
            {
                string fallback;
                if (!TryGetFallback(id, out fallback)
                    || string.Equals(template, fallback, StringComparison.Ordinal))
                {
                    throw;
                }

                return string.Format(CultureInfo.InvariantCulture, fallback, arguments);
            }
        }
    }
}
