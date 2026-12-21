using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace GharGharLudo.Tests
{
    sealed class TestFailure : Exception { public TestFailure(string m) : base(m) { } }

    static class Assert
    {
        public static void True(bool c, string msg) { if (!c) throw new TestFailure(msg); }
        public static void Throws(Action a, string msg) { try { a(); } catch (Exception e) when (!(e is TestFailure)) { return; } throw new TestFailure(msg + ": no error was raised"); }
        public static void Near(double a, double b, double tol, string msg)
        {
            if (Math.Abs(a - b) > tol) throw new TestFailure($"{msg}: expected {b:0.#####} +/- {tol}, got {a:0.#####}");
        }
        public static void Equal<T>(T a, T b, string msg)
        {
            if (!EqualityComparer<T>.Default.Equals(a, b)) throw new TestFailure($"{msg}: expected {b}, got {a}");
        }
    }

    static class Runner
    {
        public static int Run(IEnumerable<(string name, Action test)> tests)
        {
            int pass = 0, fail = 0;
            foreach (var (name, test) in tests)
            {
                var sw = Stopwatch.StartNew();
                try
                {
                    test();
                    pass++;
                    Console.WriteLine($"PASS  {name}  ({sw.ElapsedMilliseconds} ms)");
                }
                catch (Exception e)
                {
                    fail++;
                    Console.WriteLine($"FAIL  {name}: {e.Message}");
                    if (!(e is TestFailure)) Console.WriteLine(e.StackTrace);
                }
            }
            Console.WriteLine($"\n{pass} passed, {fail} failed");
            return fail == 0 ? 0 : 1;
        }
    }
}
