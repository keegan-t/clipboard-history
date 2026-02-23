using System.Text.RegularExpressions;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Jace;
using ClipboardHistory.Services;

namespace ClipboardHistory.ViewModels;

public partial class QuickCalcViewModel : ObservableObject
{
    private readonly ClipboardMonitorService _monitor;
    private static readonly CalculationEngine _engine = new();

    [ObservableProperty] private string _expression = string.Empty;
    [ObservableProperty] private string _result = string.Empty;
    [ObservableProperty] private bool _hasError;

    // Set by the window before Confirm so the VM knows whether to suppress the copy toast
    public bool IsPaste { get; set; }

    public event EventHandler? RequestClose;

    public QuickCalcViewModel(ClipboardMonitorService monitor)
    {
        _monitor = monitor;
    }

    partial void OnExpressionChanged(string value) => Evaluate(value);

    private void Evaluate(string expr)
    {
        if (string.IsNullOrWhiteSpace(expr))
        {
            Result = string.Empty;
            HasError = false;
            return;
        }

        try
        {
            string balanced = BalanceBrackets(expr);
            bool isTime = ContainsTime(balanced);
            double d = _engine.Calculate(isTime ? TimeToSeconds(balanced) : balanced);
            Result = isTime && !double.IsNaN(d) && !double.IsInfinity(d)
                ? FormatAsTime(d)
                : FormatResult(d);
            HasError = false;
        }
        catch
        {
            Result = string.Empty;
            HasError = true;
        }
    }

    // ── Time arithmetic ─────────────────────────────────────────────────────────

    // Matches H:MM:SS (group 1-3) or M:SS (group 4-5)
    private static readonly Regex _timeRegex =
        new(@"\b(\d+):(\d{2}):(\d{2})\b|\b(\d+):(\d{2})\b", RegexOptions.Compiled);

    private static bool ContainsTime(string expr) => _timeRegex.IsMatch(expr);

    private static string TimeToSeconds(string expr) =>
        _timeRegex.Replace(expr, m =>
        {
            double seconds = m.Groups[1].Success
                ? double.Parse(m.Groups[1].Value) * 3600
                  + double.Parse(m.Groups[2].Value) * 60
                  + double.Parse(m.Groups[3].Value)
                : double.Parse(m.Groups[4].Value) * 60
                  + double.Parse(m.Groups[5].Value);
            return seconds.ToString();
        });

    private static string FormatAsTime(double totalSeconds)
    {
        bool negative = totalSeconds < 0;
        long abs = (long)Math.Round(Math.Abs(totalSeconds));
        long h = abs / 3600;
        long m = abs % 3600 / 60;
        long s = abs % 60;

        string time = h > 0 ? $"{h}:{m:D2}:{s:D2}" : $"{m}:{s:D2}";
        return negative ? $"-{time}" : time;
    }

    // ── Bracket balancing ────────────────────────────────────────────────────────

    private static string BalanceBrackets(string expr)
    {
        int needOpen = 0;
        int depth = 0;

        foreach (char c in expr)
        {
            if (c == '(') depth++;
            else if (c == ')')
            {
                if (depth == 0) needOpen++;
                else depth--;
            }
        }

        if (needOpen == 0 && depth == 0) return expr;
        return new string('(', needOpen) + expr + new string(')', depth);
    }

    // ── Number formatting ────────────────────────────────────────────────────────

    private static string FormatResult(double d)
    {
        if (double.IsNaN(d) || double.IsInfinity(d))
            return d.ToString();

        // Whole numbers with no floating-point noise
        if (Math.Abs(d - Math.Round(d)) < 1e-10 && Math.Abs(d) < 1e15)
            return ((long)Math.Round(d)).ToString();

        // Up to 10 significant figures, strip trailing zeros
        return d.ToString("G10").TrimEnd('0').TrimEnd('.');
    }

    [RelayCommand]
    private void UseResult()
    {
        if (!string.IsNullOrEmpty(Result))
            Expression = Result;
    }

    [RelayCommand]
    private void Confirm()
    {
        if (HasError || string.IsNullOrEmpty(Result)) return;

        _monitor.SuppressNextUpdate();
        Clipboard.SetText(Result);
        RequestClose?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel() => RequestClose?.Invoke(this, EventArgs.Empty);
}