// check.sh puts this file in the temporary game. It has one fault or more for each rule of CSharpRules.globalconfig.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

// Games need this for Unity. CA1852 must find NotSealed also with it.
[assembly: InternalsVisibleTo("Tests")]

public enum Kind { A, B }

public struct Point
{
    private readonly int x;
    public Point(int x) { this.x = x; }
    public int X => this.x;
}

internal class NotSealed { }

public class NoHashCode
{
    public override bool Equals(object other) => true;
}

public class NoEqualsOfObject : IEquatable<NoEqualsOfObject>
{
    public bool Equals(NoEqualsOfObject other) => true;
}

public class NotDisposable
{
    private readonly FileStream file = new("a", FileMode.Open);
    public long Length => this.file.Length;
}

public class NotDisposed : IDisposable
{
    private readonly FileStream file = new("a", FileMode.Open);
    public long Length => this.file.Length;
    public void Dispose() { }
}

public class GameFaults
{
    public static int visible;

    public Task Work(CancellationToken token = default) => Task.Delay(1, token);
    public ValueTask<int> Value() => new(1);
    public async Task Use(Stream file)
    {
        await Task.Yield();
        file.WriteByte(1);
    }

    public async void AsyncVoid() => await this.Work();
    public void AsyncLambda() => new List<int>().ForEach(async _ => await this.Work());
    public void Blocks() => this.Work().Wait();
    public void NotObserved() { this.Work(); }
    public async Task NotAwaited()
    {
        this.Work();
        await this.Work();
    }
    public async Task TokenIsNotPassedOn(CancellationToken token) => await this.Work();
    public async Task AwaitsTwice()
    {
        var value = this.Value();
        await value;
        await value;
    }
    public Task DisposesTooEarly()
    {
        using var file = new FileStream("a", FileMode.Open);
        return this.Use(file);
    }

    public void CatchesAll()
    {
        try
        {
            this.Blocks();
        }
        catch (Exception) { }
    }
    public void LosesTheStack()
    {
        try
        {
            this.Blocks();
        }
        catch (IOException e)
        {
            throw e;
        }
    }
    public void ThrowsException() => throw new Exception("a");

    public int MissesB(Kind kind) => kind switch { Kind.A => 1 };
    public int ReadsTwice(IEnumerable<int> numbers) => numbers.Count() + numbers.Sum();
    public bool Starts(string text) => text.StartsWith("a");
    public string Lower(string text) => text.ToLower();
    public string Text(float number) => number.ToString();

    public int Shared() => Random.Shared.Next();
    public int NoSeed() => new RamenSea.Foundation.General.PredictableRandom().Next();
    public long Timestamp() => RamenSea.Foundation.General.TimeUtility.TimestampSeconds();
    public DateTime Now() => DateTime.UtcNow;
}
