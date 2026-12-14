# Can we report this match again?

A player confirms a score. A moment later, a background job tries to submit the same result. A permanent ban on repeat submissions seems sensible until an organizer resets a match after a disputed call.

This is a standalone C# model of a decision from [ChaosControl](https://chaoscontrol.gg/). It uses synthetic data. The production services and their configuration stay private.

## Run the examples

With the .NET 10 SDK installed, run `dotnet test` in this directory. The tests use fixed timestamps and need no database or tournament account.

## The decision

[ReportPolicy.cs](ReportPolicy.cs) handles a **new submission** for one match. A confirmation of an existing pending report is a different operation. The caller supplies the last successful write for this match, if any.

| What we know | Next action |
| --- | --- |
| A report is already awaiting confirmation | Keep the pending report |
| A write succeeded within the guard window, including the boundary | Reject the repeat |
| No recent write and both players must confirm | Ask the opponent |
| No recent write and no confirmation is required | Attempt submission to the bracket provider |

A match can be reported again once the local window expires **if the provider allows it**. Time alone cannot tell us whether the organizer actually reset the match. The tradeoff is that a legitimate immediate correction may have to wait.

## What the tests establish

[ReportPolicyTests.cs](ReportPolicyTests.cs) covers the decision boundary, a delayed retry, pending reports and a later attempt after a reset. The example uses a configurable window. A failed submission must never update the last successful write.

Two workers could still read the same old state before either writes. A production integration that needs to handle that race has to coordinate those workers and reconcile uncertain responses with the provider. This model only decides what to do with the state it has.
