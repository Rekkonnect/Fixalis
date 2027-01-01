# Diagnostic Rules Index

Generated from the analyzer diagnostic descriptor storage.

Rule ID | Category | Severity | Title
-------- | ---------- | ---------- | ------
[FXL0001](./FXL0001.md) | Asynchrony | Warning | Avoid synchronous awaiting
[FXL0002](./FXL0002.md) | Asynchrony | Warning | Avoid blocking on an awaitable reference
[FXL0003](./FXL0003.md) | Performance | Warning | Keep accessors trivial
[FXL0004](./FXL0004.md) | Guidelines | Info | The method can be made static
[FXL0005](./FXL0005.md) | Guidelines | Warning | The class can be made static
[FXL0006](./FXL0006.md) | Concurrency | Warning | Avoid blocking in static initialization
[FXL0017](./FXL0017.md) | Validity | Warning | Nullability attribute on a non-boolean method
[FXL0018](./FXL0018.md) | Brevity | Warning | Redundant null check on non-nullable symbol
[FXL0019](./FXL0019.md) | Guidelines | Info | Prefer 'is null' over '== null'
[FXL0020](./FXL0020.md) | Performance | Warning | Cancellation token available but not passed
[FXL0021](./FXL0021.md) | Guidelines | Warning | Avoid tuples
[FXL0022](./FXL0022.md) | Guidelines | Warning | Avoid using ValueTuple/Tuple type name
[FXL0023](./FXL0023.md) | Guidelines | Info | Prefer naming tuple fields
[FXL0024](./FXL0024.md) | Guidelines | Warning | Tuple field names do not match
[FXL0025](./FXL0025.md) | Guidelines | Warning | Global using in file with other elements
[FXL0026](./FXL0026.md) | Validity | Warning | Type name may conflict
[FXL0027](./FXL0027.md) | Brevity | Info | Redundant namespace alias
[FXL0028](./FXL0028.md) | Design | Warning | Prefer a static type over dynamic
[FXL0029](./FXL0029.md) | Validity | Warning | Dynamic member access will fail
[FXL0030](./FXL0030.md) | Validity | Warning | Invalid BindingFlags combination
[FXL0031](./FXL0031.md) | Guidelines | Info | Prefer nameof for reflection
[FXL0033](./FXL0033.md) | Guidelines | Warning | Switch cases not in enum declaration order
[FXL0034](./FXL0034.md) | Validity | Warning | Unintended enum pattern matching
[FXL0035](./FXL0035.md) | Guidelines | Info | Constant on LHS of comparison
[FXL0036](./FXL0036.md) | Design | Warning | Contract call removed in Release
[FXL0038](./FXL0038.md) | Performance | Info | Empty string allocation
[FXL0039](./FXL0039.md) | Guidelines | Warning | Unnecessary ref on reference type
[FXL0040](./FXL0040.md) | Design | Warning | Struct parameter mutation without ref
[FXL0041](./FXL0041.md) | Validity | Warning | Unsafe.SizeOf on reference type
[FXL0043](./FXL0043.md) | Performance | Info | Method should accept CancellationToken
[FXL0046](./FXL0046.md) | Asynchrony | Info | APM pattern can be modernized
[FXL0048](./FXL0048.md) | Performance | Info | LINQ filtering order can be optimized
[FXL0049](./FXL0049.md) | Guidelines | Warning | Override passes a fixed value instead of a parameter
[FXL0050](./FXL0050.md) | Guidelines | Info | Avoid events
[FXL0051](./FXL0051.md) | Guidelines | Info | Avoid do-while loops
[FXL0052](./FXL0052.md) | Guidelines | Info | Complex while condition
[FXL0053](./FXL0053.md) | Validity | Warning | ArgumentException should name the parameter
[FXL0054](./FXL0054.md) | Performance | Warning | CancellationToken parameter should be last
[FXL0055](./FXL0055.md) | Validity | Warning | Rethrow loses the original stack trace
[FXL0056](./FXL0056.md) | Validity | Warning | Throwing in finally masks the original exception
[FXL0057](./FXL0057.md) | Concurrency | Warning | Lock on a weak identity object
[FXL0058](./FXL0058.md) | Validity | Warning | Override changes base signature modifiers
[FXL0059](./FXL0059.md) | Concurrency | Warning | Public static mutable field
[FXL0060](./FXL0060.md) | Validity | Warning | ThrowIfNull on a value type
[FXL0061](./FXL0061.md) | Performance | Info | Prefer Guid.Empty
[FXL0062](./FXL0062.md) | Performance | Info | Redundant dictionary or set lookup
[FXL0063](./FXL0063.md) | Performance | Info | Prefer Any over Count comparisons
[FXL0064](./FXL0064.md) | Asynchrony | Warning | Avoid async void
[FXL0065](./FXL0065.md) | Asynchrony | Warning | Run TCS continuations asynchronously
[FXL0068](./FXL0068.md) | Asynchrony | Warning | Task result is not observed
[FXL0069](./FXL0069.md) | Performance | Warning | Regex without a timeout
[FXL0070](./FXL0070.md) | Validity | Warning | Equals is overridden without GetHashCode
[FXL0071](./FXL0071.md) | Performance | Warning | Enumerable is enumerated more than once
[FXL0072](./FXL0072.md) | Asynchrony | Warning | Await work before disposing
[FXL0073](./FXL0073.md) | Asynchrony | Warning | Avoid directly returning an invoked task
[FXL0074](./FXL0074.md) | Asynchrony | Warning | ValueTask should be consumed once
[FXL0075](./FXL0075.md) | Validity | Warning | Custom interpolated string handler lacks a constructor
[FXL0076](./FXL0076.md) | Validity | Warning | Collection builder method has the wrong shape
[FXL0077](./FXL0077.md) | Guidelines | Info | Local functions are nested too deeply
[FXL0078](./FXL0078.md) | Design | Info | Extract a shared interface
[FXL0079](./FXL0079.md) | Design | Info | Inheritance chain is too deep
[FXL0080](./FXL0080.md) | Design | Hidden | Override skips the base implementation
[FXL0081](./FXL0081.md) | Design | Info | Sibling overrides duplicate logic
[FXL0082](./FXL0082.md) | Guidelines | Info | Use a range-based foreach
[FXL0083](./FXL0083.md) | Guidelines | Info | Object initializer members are out of declaration order
[FXL0084](./FXL0084.md) | Guidelines | Info | With expressions are out of declaration order
[FXL0085](./FXL0085.md) | Guidelines | Info | Property pattern members are out of declaration order
[FXL0086](./FXL0086.md) | Validity | Warning | NotNullIfNotNull names an unknown parameter
[FXL0087](./FXL0087.md) | Validity | Warning | MemberNotNull attribute misuse
[FXL0088](./FXL0088.md) | Validity | Warning | DoesNotReturnIf on a non-boolean parameter
[FXL0089](./FXL0089.md) | Design | Info | Incomplete awaitable pattern
[FXL0090](./FXL0090.md) | Design | Info | Incomplete IEnumerable contract
[FXL0091](./FXL0091.md) | Validity | Warning | NotNull attribute misuse
[FXL0092](./FXL0092.md) | Validity | Warning | MaybeNull attribute misuse
[FXL0093](./FXL0093.md) | Validity | Warning | AllowNull attribute misuse
[FXL0094](./FXL0094.md) | Validity | Warning | DisallowNull attribute misuse
[FXL0095](./FXL0095.md) | Guidelines | Info | Common using can be made global
[FXL0096](./FXL0096.md) | Guidelines | Info | Parameter only forwards an argument into a parameter that is never read
[FXL0097](./FXL0097.md) | Design | Info | Primary constructor parameter is captured directly
[FXL0098](./FXL0098.md) | Guidelines | Info | Lambda body is longer than the configured threshold
[FXL0099](./FXL0099.md) | Guidelines | Info | Anonymous method body is longer than the configured threshold
[FXL0100](./FXL0100.md) | Design | Info | Local function reads an enclosing parameter directly
[FXL0101](./FXL0101.md) | Design | Info | Local function parameter always receives the same value
[FXL0104](./FXL0104.md) | Performance | Info | Static disposable field is initialized eagerly
[FXL0102](./FXL0102.md) | Guidelines | Info | Local functions should follow a return
[FXL0103](./FXL0103.md) | Design | Info | Local function declarable in inner block
[FXL0105](./FXL0105.md) | Asynchrony | Warning | Awaited task is already complete
[FXL0106](./FXL0106.md) | Asynchrony | Warning | Awaitable passed to non-awaiting call
[FXL0107](./FXL0107.md) | Asynchrony | Warning | Task-typed local is never observed
[FXL0108](./FXL0108.md) | Performance | Info | Required member has a redundant initializer
[FXL0109](./FXL0109.md) | Validity | Warning | MemberNotNullWhen requires a bool-returning method
[FXL0110](./FXL0110.md) | Validity | Warning | MemberNotNull lists no member names
[FXL0111](./FXL0111.md) | Validity | Warning | Type declares Add but does not implement IEnumerable
[FXL0112](./FXL0112.md) | Validity | Warning | IEquatable&lt;T&gt; without object.Equals
[FXL0113](./FXL0113.md) | Validity | Warning | User-defined == has no matching Equals
[FXL0114](./FXL0114.md) | Validity | Warning | Custom interpolated string handler lacks AppendLiteral
[FXL0115](./FXL0115.md) | Validity | Warning | Custom interpolated string handler lacks AppendFormatted
[FXL0116](./FXL0116.md) | Performance | Info | Prefer TimeSpan.Zero
[FXL0117](./FXL0117.md) | Performance | Info | Prefer DateTime.UnixEpoch
[FXL0118](./FXL0118.md) | Performance | Info | Prefer Array.Empty&lt;T&gt;()
[FXL0119](./FXL0119.md) | Asynchrony | Warning | Do not store a ValueTask
[FXL0120](./FXL0120.md) | Asynchrony | Warning | Do not return a consumed ValueTask
[FXL0121](./FXL0121.md) | Validity | Warning | Dynamic result cannot be converted

