# SHIP-142 — Proof on a fresh clone

```
$ git clone --branch SHIP-142-remote-surcharge-rounding file://$PWD "<tmp>"
$ cd <tmp> && git log --oneline -1
a87ca2a test: address review findings (SHIP-142)
$ dotnet build ShippingDemo.slnx -v q
    0 Warning(s)
    0 Error(s)
$ dotnet test ShippingDemo.slnx -v q
Passed!  - Failed:     0, Passed:    46, Skipped:     0, Total:    46, Duration: 93 ms - Shipping.Core.Tests.dll (net10.0)
```
