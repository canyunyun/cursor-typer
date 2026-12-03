using System.Runtime.InteropServices;
using CursorTyper;

var tests = new List<(string Name, Action Run)>
{
    ("CRLF 和单个换行都规范为换行片段", TestNewlines),
    ("中文和 emoji 保持字素完整", TestUnicode),
    ("标签页变四个空格、控制字符被过滤", TestWhitespace),
    ("空格换行模式不产生换行片段", TestSpaceNewline),
    ("设置范围会被修正", TestSettingsNormalization),
    ("64 位 INPUT 结构大小正确", TestInputSize),
};

var failures = 0;
foreach (var test in tests)
{
    try
    {
        test.Run();
        Console.WriteLine($"PASS  {test.Name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"FAIL  {test.Name}: {ex.Message}");
    }
}

Console.WriteLine(failures == 0 ? "所有测试通过。" : $"{failures} 个测试失败。");
return failures == 0 ? 0 : 1;

static void TestNewlines()
{
    var pieces = TextPreparation.Prepare("A\r\nB\rC\nD", NewlineMode.Enter);
    Equal(7, pieces.Count);
    Equal("A", pieces[0].Text);
    True(pieces[1].IsLineBreak);
    Equal("B", pieces[2].Text);
    True(pieces[3].IsLineBreak);
}

static void TestUnicode()
{
    const string family = "👨‍👩‍👧‍👦";
    const string accented = "e\u0301";
    var pieces = TextPreparation.Prepare($"{family}{accented}", NewlineMode.Enter);
    Equal(2, pieces.Count);
    Equal(family, pieces[0].Text);
    Equal(accented, pieces[1].Text);
    Equal(2, TextPreparation.CountTextElements(family + accented));
}

static void TestWhitespace()
{
    var pieces = TextPreparation.Prepare("A\tB\u0001C", NewlineMode.Enter);
    Equal("A    BC", string.Concat(pieces.Select(piece => piece.Text)));
}

static void TestSpaceNewline()
{
    var pieces = TextPreparation.Prepare("A\r\nB", NewlineMode.Space);
    Equal("A B", string.Concat(pieces.Select(piece => piece.Text)));
    True(pieces.All(piece => !piece.IsLineBreak));
}

static void TestSettingsNormalization()
{
    var settings = new AppSettings
    {
        IntervalMs = 0,
        JitterPercent = 200,
        LinePauseMs = 99999,
        CountdownSeconds = 42,
    };
    settings.Normalize();
    Equal(1, settings.IntervalMs);
    Equal(100, settings.JitterPercent);
    Equal(2000, settings.LinePauseMs);
    Equal(10, settings.CountdownSeconds);
}

static void TestInputSize()
{
    var expected = Environment.Is64BitProcess ? 40 : 28;
    Equal(expected, Marshal.SizeOf<NativeMethods.INPUT>());
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"期望 {expected}，实际 {actual}。");
    }
}

static void True(bool condition)
{
    if (!condition)
    {
        throw new InvalidOperationException("条件不成立。");
    }
}
