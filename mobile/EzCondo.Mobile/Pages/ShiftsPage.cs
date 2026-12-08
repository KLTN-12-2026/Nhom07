using System.Globalization;
using EzCondo.Mobile.Contracts;
using Microsoft.Maui.Controls.Shapes;

namespace EzCondo.Mobile.Pages;

public sealed class ShiftsPage : DataPage
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly Color Accent = Color.FromArgb("#1E56A0");
    private static readonly Color Outline = Color.FromArgb("#DCE5F0");
    private static readonly Color Surface = Color.FromArgb("#F4F7FA");
    private static readonly Color CalendarSurface = Color.FromArgb("#EFF4FA");
    private static readonly Color Paid = Color.FromArgb("#FDE047");
    private static readonly Color Unpaid = Color.FromArgb("#DC2626");
    private static readonly Color PaidInk = Color.FromArgb("#422006");
    private static readonly string[] Weekdays = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];

    private readonly Dictionary<DateOnly, Border> dateCells = [];
    private DateOnly month;
    private bool monthInitialized;
    private DateOnly selected;
    private Dictionary<DateOnly, WorkDayDto> days = [];
    private Border dayDetails = null!;

    public ShiftsPage() : base("Bảng công")
    {
        BackgroundColor = Color.FromArgb("#F8FAFC");
        Body.Spacing = 14;
        Body.Padding = new Thickness(12, 12, 12, 24);
    }

    protected override async Task Load()
    {
        var records = await App.Api.Get<List<WorkRecordDto>>("work-records");
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (!monthInitialized)
        {
            var latest = records.OrderByDescending(x => x.Month, StringComparer.Ordinal).FirstOrDefault();
            month = DateOnly.TryParseExact(latest?.Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var first) ? first : new DateOnly(today.Year, today.Month, 1);
            monthInitialized = true;
        }

        var record = records.FirstOrDefault(x => x.Month == month.ToString("yyyy-MM", CultureInfo.InvariantCulture));
        var entries = record is { Id: var id } && id != Guid.Empty
            ? await App.Api.Get<List<WorkDayDto>>($"work-records/{id}/days") : [];
        days = entries.ToDictionary(day => day.Date);
        if (selected.Year != month.Year || selected.Month != month.Month || selected == default)
            selected = today.Year == month.Year && today.Month == month.Month ? today : days.Keys.Order().FirstOrDefault(month);

        Body.Clear();
        Body.Add(MonthPicker());
        Body.Add(MonthOverview(record));
        Body.Add(Calendar());
        dayDetails = Panel();
        UpdateDayDetails();
        Body.Add(dayDetails);
        Body.Add(LeaveList());
    }

    private Border MonthPicker()
    {
        var previous = MonthButton("‹", "Tháng trước", () => SelectMonth(month.AddMonths(-1)));
        previous.IsEnabled = month != DateOnly.MinValue;
        var next = MonthButton("›", "Tháng sau", () => SelectMonth(month.AddMonths(1)));
        next.IsEnabled = month is not { Year: 9999, Month: 12 };
        var heading = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = [new(44), new(GridLength.Star), new(44)]
        };
        var caption = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        caption.Add(Center("Bảng chấm công", 12, Ui.Muted));
        caption.Add(Center($"Tháng {month.Month} / {month.Year}", 20, Ui.Ink, true));
        heading.Add(previous);
        heading.Add(caption, 1);
        heading.Add(next, 2);
        var tabs = new List<View>();
        var priorMonths = Math.Min(2, (month.Year - 1) * 12 + month.Month - 1);
        for (var offset = -priorMonths; offset <= 0; offset++)
        {
            var date = month.AddMonths(offset);
            tabs.Add(MonthButton($"Tháng {date.Month}", $"Tháng {date.Month}/{date.Year}", () => SelectMonth(date), date == month));
        }
        return Panel(heading, Ui.Columns([.. tabs]));
    }

    private static Button MonthButton(string text, string description, Func<Task> action, bool active = false)
    {
        var button = Ui.Action(text, action, !active);
        button.BackgroundColor = active ? Accent : Surface;
        button.TextColor = active ? Colors.White : Ui.Ink;
        button.Padding = 0;
        button.MinimumHeightRequest = 44;
        button.FontSize = text.Length == 1 ? 24 : 12;
        button.CornerRadius = 9;
        SemanticProperties.SetDescription(button, description);
        return button;
    }

    private Task SelectMonth(DateOnly date)
    {
        if (date == month) return Task.CompletedTask;
        month = date;
        return Reload();
    }

    private Border MonthOverview(WorkRecordDto? record)
    {
        var worked = days.Values.Sum(day => day.WorkedDays);
        var paid = days.Values.Sum(day => day.PaidLeaveDays);
        var unpaid = days.Values.Sum(day => day.UnpaidLeaveDays);
        var stats = Ui.Columns(
            Metric("Ngày làm", days.Count == 0 ? "—" : Number(worked), Colors.White, Ui.Ink),
            Metric("Nghỉ có lương", Number(days.Count == 0 ? record?.PaidLeaveDays : paid), Paid, PaidInk),
            Metric("Nghỉ không lương", Number(days.Count == 0 ? record?.UnpaidLeaveDays : unpaid), Unpaid, Colors.White));
        stats.ColumnSpacing = 6;
        var content = new List<View>
        {
            Ui.Row(Ui.Section("Tổng quan tháng"), Ui.Pill($"{days.Count} ngày có chi tiết", CalendarSurface, Accent)),
            stats
        };
        if (worked + paid + unpaid > 0)
        {
            var bar = new Grid { HeightRequest = 8, BackgroundColor = CalendarSurface };
            foreach (var (value, color) in new[] { (worked, Accent), (paid, Paid), (unpaid, Unpaid) })
            {
                if (value == 0) continue;
                bar.ColumnDefinitions.Add(new ColumnDefinition(new GridLength((double)value, GridUnitType.Star)));
                bar.Add(new BoxView { Color = color }, bar.ColumnDefinitions.Count - 1);
            }
            content.Add(bar);
        }
        if (record is not null)
        {
            content.Add(Ui.Text($"{Number(record.StandardDays)} ngày công chuẩn · {Number(record.OvertimeHours)} giờ làm thêm", 12, Ui.Muted));
            if (days.Count > 0 && (paid != record.PaidLeaveDays || unpaid != record.UnpaidLeaveDays))
                content.Add(Ui.Text($"Tổng nghỉ theo bảng tháng: {Number(record.PaidLeaveDays)} ngày có lương · {Number(record.UnpaidLeaveDays)} ngày không lương", 12, Ui.Muted));
            if (!string.IsNullOrWhiteSpace(record.Note)) content.Add(Ui.Text(record.Note, 12, Ui.Muted));
        }
        return Panel([.. content]);
    }

    private Border Calendar()
    {
        dateCells.Clear();
        var grid = new Grid { ColumnSpacing = 4, RowSpacing = 5 };
        var offset = ((int)month.DayOfWeek + 6) % 7;
        var length = DateTime.DaysInMonth(month.Year, month.Month);
        for (var column = 0; column < 7; column++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.RowDefinitions.Add(new RowDefinition(new GridLength(26)));
        for (var row = 0; row < (offset + length + 6) / 7; row++)
            grid.RowDefinitions.Add(new RowDefinition(new GridLength(46)));
        for (var column = 0; column < 7; column++)
            grid.Add(Center(Weekdays[column], 12, Ui.Muted, true), column, 0);
        for (var index = 0; index < length; index++)
        {
            var date = month.AddDays(index);
            var day = days.GetValueOrDefault(date);
            var cell = DayCell(date, day);
            dateCells.Add(date, cell);
            grid.Add(cell, (offset + index) % 7, (offset + index) / 7 + 1);
        }
        var legend = Panel(Ui.Columns(Legend("Ngày làm", Colors.White), Legend("Nghỉ có lương", Paid)),
            Ui.Columns(Legend("Nghỉ không lương", Unpaid), Legend("Nghỉ theo lịch", CalendarSurface)));
        legend.Padding = new Thickness(9);
        var card = Panel(Ui.Row(Ui.Section("Lịch chấm công"), Ui.Text("Chạm ngày để xem", 12, Ui.Muted)), legend, grid);
        card.BackgroundColor = CalendarSurface;
        return card;
    }

    private Border DayCell(DateOnly date, WorkDayDto? day)
    {
        var marked = date == selected;
        var (fill, ink, label, shortLabel) = DayStyle(day);
        var text = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center };
        text.Add(Center(date.Day.ToString(), 14, ink, true));
        text.Add(Center(shortLabel, 10, ink));
        var cell = new Border
        {
            BackgroundColor = fill, Stroke = marked ? Accent : Outline, StrokeThickness = marked ? 2 : 1,
            StrokeShape = new RoundRectangle { CornerRadius = 8 }, Content = text
        };
        return Ui.Tap(cell, $"{date.ToString("dd/MM/yyyy", Vietnamese)}, {label}", async () =>
        {
            dateCells[selected].Stroke = Outline;
            dateCells[selected].StrokeThickness = 1;
            selected = date;
            cell.Stroke = Accent;
            cell.StrokeThickness = 2;
            UpdateDayDetails();
            if (Content is ScrollView scroll) await scroll.ScrollToAsync(dayDetails, ScrollToPosition.MakeVisible, true);
        });
    }

    private void UpdateDayDetails()
    {
        var day = days.GetValueOrDefault(selected);
        var (fill, ink, label, _) = DayStyle(day);
        var title = Ui.Row(Ui.Text(selected.ToString("dddd, dd/MM/yyyy", Vietnamese), 16, Ui.Ink, true), Ui.Pill(label, fill, ink));
        if (day is null) dayDetails.Content = Ui.Stack(title, Ui.Text("Ngày này chưa có dữ liệu chấm công.", 13, Ui.Muted));
        else if (day is { WorkedDays: 0, PaidLeaveDays: 0, UnpaidLeaveDays: 0 })
            dayDetails.Content = Ui.Stack(title, Ui.Text("Ngày nghỉ theo lịch đã được ghi nhận.", 13, Ui.Muted));
        else
            dayDetails.Content = Ui.Stack(title, Ui.Columns(
                Metric("Công làm", Number(day.WorkedDays), Surface, Accent),
                Metric("Nghỉ có lương", Number(day.PaidLeaveDays), Surface, Ui.Ink),
                Metric("Nghỉ không lương", Number(day.UnpaidLeaveDays), Surface, Ui.Ink)));
    }

    private Border LeaveList()
    {
        var leave = days.Values.Where(day => day.PaidLeaveDays > 0 || day.UnpaidLeaveDays > 0).OrderBy(day => day.Date).ToList();
        var content = new List<View> { Ui.Row(Ui.Section("Chi tiết ngày nghỉ"), Ui.Text($"{leave.Count} ngày", 12, Ui.Muted)) };
        if (leave.Count == 0) content.Add(Ui.Text("Chưa có ngày nghỉ có lương hoặc không lương được ghi nhận theo ngày.", 13, Ui.Muted));
        foreach (var day in leave)
        {
            var (fill, ink, label, _) = DayStyle(day);
            var row = Panel(Ui.Row(Ui.Stack(
                Ui.Text(day.Date.ToString("dddd, dd/MM/yyyy", Vietnamese), 13, Ui.Ink, true),
                Ui.Text($"{Number(day.PaidLeaveDays)} ngày có lương · {Number(day.UnpaidLeaveDays)} ngày không lương", 11, Ui.Muted)),
                Ui.Pill(label, fill, ink)));
            row.BackgroundColor = Surface;
            row.Padding = new Thickness(10);
            content.Add(row);
        }
        return Panel([.. content]);
    }

    private static (Color Fill, Color Ink, string Label, string ShortLabel) DayStyle(WorkDayDto? day) => day switch
    {
        null => (Surface, Ui.Muted, "Chưa ghi nhận", "—"),
        { PaidLeaveDays: > 0, UnpaidLeaveDays: > 0 } => (Unpaid, Colors.White, "Nghỉ hỗn hợp", "CL/KL"),
        { UnpaidLeaveDays: > 0 } => (Unpaid, Colors.White, "Nghỉ không lương", "KL"),
        { PaidLeaveDays: > 0 } => (Paid, PaidInk, "Nghỉ có lương", "CL"),
        { WorkedDays: > 0 } => (Colors.White, Ui.Ink, "Ngày làm", Number(day.WorkedDays)),
        _ => (CalendarSurface, Ui.Muted, "Nghỉ theo lịch", "N")
    };

    private static View Legend(string text, Color color) => Ui.Leading(new Border
    {
        BackgroundColor = color, Stroke = Outline, StrokeThickness = 1, WidthRequest = 13, HeightRequest = 13,
        StrokeShape = new RoundRectangle { CornerRadius = 3 }, VerticalOptions = LayoutOptions.Center
    }, Ui.Text(text, 11));

    private static Border Metric(string label, string value, Color background, Color foreground)
    {
        var card = Panel(Ui.Text(label, 11, foreground), Ui.Text(value, 22, foreground, true));
        card.BackgroundColor = background;
        card.Padding = new Thickness(8);
        ((VerticalStackLayout)card.Content!).Spacing = 4;
        return card;
    }

    private static Border Panel(params View[] children)
    {
        var panel = Ui.Card(children);
        panel.Stroke = Outline;
        panel.StrokeShape = new RoundRectangle { CornerRadius = 12 };
        panel.Padding = new Thickness(13);
        return panel;
    }

    private static Label Center(string text, double size, Color color, bool bold = false)
    {
        var label = Ui.Text(text, size, color, bold);
        label.HorizontalTextAlignment = TextAlignment.Center;
        label.VerticalTextAlignment = TextAlignment.Center;
        return label;
    }

    private static string Number(decimal? value) => value?.ToString("0.##", Vietnamese) ?? "—";
}
