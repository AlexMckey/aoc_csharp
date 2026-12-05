# Memo — function memoization

Namespace: **`McKeyLib.Memoization`** (folder `Memo/`).

> Named `Memoization` so the type `Memo` does not collide with a `…Memo` namespace in C#.

Single-threaded `Dictionary` cache for pure / recursive DP (typical AoC).

## API

| API | Role |
|-----|------|
| `Memo.Of(f)` | non-recursive wrap → `Func<K,V>` |
| `Memo.Rec(body)` | recursive; `body(recur, key)` → `Func<K,V>` |

Only these two entry points (no inspectable cache / LRU / stats in v1).

## Examples

```csharp
using McKeyLib.Memoization;

// Fibonacci
var fib = Memo.Rec<int, long>((fib, n) =>
    n <= 1 ? n : fib(n - 1) + fib(n - 2));
fib(40); // 102334155

// Multi-arg: pack into a key type
var dp = Memo.Rec<(int I, int Left), long>((dp, s) =>
{
    if (s.Left == 0) return 1;
    return dp((s.I + 1, s.Left - 1));
});

// Non-recursive
var costly = Memo.Of<string, int>(s => s.Length);
```

## Keys

`TKey` must implement proper `Equals` / `GetHashCode` (records, `Pos`, `ValueTuple`, …).  
Avoid mutable arrays as keys.

## Delegate

```csharp
public delegate TValue MemoRecur<TKey, TValue>(Func<TKey, TValue> recur, TKey key)
    where TKey : notnull;
```

## Files

```
Memo/
  Memo.cs      # Memo.Of, Memo.Rec, MemoRecur
  README.md
```
