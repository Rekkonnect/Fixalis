# Diagnostic Rules Index

Generated from the analyzer diagnostic descriptor storage.

Rule ID | Category | Severity | Title
-------- | ---------- | ---------- | ------
[FXL0001](./FXL0001.md) | Asynchrony | Warning | Avoid using Task.Wait
[FXL0002](./FXL0002.md) | Asynchrony | Warning | Avoid using Task.Wait
[FXL0003](./FXL0003.md) | Guidelines | Warning | Only perform trivial operations inside accessors
[FXL0004](./FXL0004.md) | Guidelines | Info | The method can be made static
[FXL0005](./FXL0005.md) | Guidelines | Warning | The class can be made static
[FXL0006](./FXL0006.md) | Concurrency | Warning | Avoid blocking the thread in static initialization context
[FXL0017](./FXL0017.md) | Validity | Warning | Nullability attribute misuse detected
[FXL0018](./FXL0018.md) | Validity | Warning | Redundant null check on non-nullable symbol
[FXL0019](./FXL0019.md) | Guidelines | Info | Prefer 'is null' over '== null'
[FXL0020](./FXL0020.md) | Design | Warning | CancellationToken available but not passed
[FXL0021](./FXL0021.md) | Guidelines | Warning | Avoid using tuples
[FXL0022](./FXL0022.md) | Guidelines | Warning | Avoid using ValueTuple/Tuple type name
[FXL0023](./FXL0023.md) | Guidelines | Info | Prefer naming tuple fields
[FXL0024](./FXL0024.md) | Guidelines | Warning | Unmatched tuple field names
[FXL0025](./FXL0025.md) | Guidelines | Warning | Global using in file with other elements
[FXL0026](./FXL0026.md) | Validity | Warning | Conflictable type identifier
[FXL0027](./FXL0027.md) | Brevity | Info | Redundant namespace alias
[FXL0028](./FXL0028.md) | Design | Warning | Dynamic code that could be static
[FXL0029](./FXL0029.md) | Validity | Warning | Dynamic member access will fail
[FXL0030](./FXL0030.md) | Validity | Warning | Invalid BindingFlags combination
[FXL0031](./FXL0031.md) | Guidelines | Info | Prefer nameof for reflection
[FXL0033](./FXL0033.md) | Guidelines | Warning | Switch cases not in enum declaration order
[FXL0034](./FXL0034.md) | Validity | Warning | Unintended enum pattern matching
[FXL0035](./FXL0035.md) | Guidelines | Info | Constant on LHS of comparison
[FXL0036](./FXL0036.md) | Design | Warning | Contract invocation elided in Release
[FXL0037](./FXL0037.md) | Design | Warning | Unnecessary list allocation
[FXL0038](./FXL0038.md) | Brevity | Info | Empty string allocation
[FXL0039](./FXL0039.md) | Guidelines | Warning | Unnecessary ref on reference type
[FXL0040](./FXL0040.md) | Design | Warning | Struct parameter mutation without ref
[FXL0041](./FXL0041.md) | Validity | Warning | Unsafe.SizeOf on reference type
[FXL0042](./FXL0042.md) | Design | Warning | CancellationToken available but not passed
[FXL0043](./FXL0043.md) | Design | Info | Method should accept CancellationToken
[FXL0044](./FXL0044.md) | Design | Info | Missing CancellationToken for attributed method
[FXL0046](./FXL0046.md) | Design | Info | APM pattern can be modernized
[FXL0047](./FXL0047.md) | Validity | Warning | Default interface method not supported
[FXL0048](./FXL0048.md) | Design | Info | LINQ filtering order can be optimized
[FXL0049](./FXL0049.md) | Guidelines | Warning | Argument passed as unused parameter in override
[FXL0050](./FXL0050.md) | Guidelines | Info | Avoid events
[FXL0051](./FXL0051.md) | Guidelines | Info | Avoid do-while loops
[FXL0052](./FXL0052.md) | Guidelines | Info | Complex while condition
[FXL0053](./FXL0053.md) | Validity | Warning | Argument exception should reference the parameter name
[FXL0054](./FXL0054.md) | Design | Warning | CancellationToken parameter should be last
[FXL0055](./FXL0055.md) | Validity | Warning | Rethrow loses the original stack trace
[FXL0056](./FXL0056.md) | Validity | Warning | Throwing in finally masks the original exception
[FXL0057](./FXL0057.md) | Concurrency | Warning | Lock on a weak identity object
[FXL0058](./FXL0058.md) | Validity | Warning | Override changes base signature modifiers
[FXL0059](./FXL0059.md) | Design | Warning | Public static mutable field
[FXL0060](./FXL0060.md) | Validity | Warning | ThrowIfNull on a value type
[FXL0061](./FXL0061.md) | Guidelines | Info | Prefer a canonical BCL constant
[FXL0062](./FXL0062.md) | Design | Info | Redundant dictionary or set lookup
[FXL0063](./FXL0063.md) | Design | Info | Prefer Any over Count comparisons
[FXL0064](./FXL0064.md) | Asynchrony | Warning | Avoid async void
[FXL0065](./FXL0065.md) | Asynchrony | Warning | TaskCompletionSource continuations should run asynchronously
[FXL0066](./FXL0066.md) | Validity | Warning | String comparison should specify comparison rules
[FXL0067](./FXL0067.md) | Validity | Warning | Formatting should specify a provider
[FXL0068](./FXL0068.md) | Asynchrony | Warning | Task result is not observed
[FXL0069](./FXL0069.md) | Validity | Warning | Regex without a timeout
[FXL0070](./FXL0070.md) | Validity | Warning | Incomplete equality contract
[FXL0071](./FXL0071.md) | Design | Warning | Enumerable is enumerated more than once
[FXL0072](./FXL0072.md) | Validity | Warning | Await work before disposing
[FXL0073](./FXL0073.md) | Asynchrony | Warning | Avoid directly returning an invoked task
[FXL0074](./FXL0074.md) | Asynchrony | Warning | ValueTask should be consumed once
[FXL0075](./FXL0075.md) | Validity | Warning | Incomplete custom interpolated string handler
[FXL0076](./FXL0076.md) | Validity | Warning | Ambiguous collection expression target
[FXL0077](./FXL0077.md) | Guidelines | Info | Local functions are nested too deeply
[FXL0078](./FXL0078.md) | Design | Info | Unrelated types share a public member contract
[FXL0079](./FXL0079.md) | Design | Info | Inheritance chain is too deep
[FXL0080](./FXL0080.md) | Design | Info | Override does not reuse the base implementation
[FXL0081](./FXL0081.md) | Design | Info | Sibling overrides duplicate logic
[FXL0082](./FXL0082.md) | Guidelines | Info | Use a range-based foreach

