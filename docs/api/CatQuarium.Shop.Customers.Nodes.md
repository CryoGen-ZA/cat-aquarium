# CatQuarium.Shop.Customers.Nodes

[API index](README.md)

## CarryOnAction

```csharp
public partial class CarryOnAction : CustomerAction
```

Source: [CarryOnAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/CarryOnAction.cs)

Customer graph node: carry on.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

## ChooseWantsAction

```csharp
public partial class ChooseWantsAction : CustomerAction
```

Source: [ChooseWantsAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/ChooseWantsAction.cs)

Customer graph node: choose wants.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

## CustomerAction

```csharp
public abstract class CustomerAction : Action
```

Source: [CustomerAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/CustomerAction.cs)

A node of the customer graph. The work is done by the `Customer` on the same object, so the graph only holds the order of things.

**Methods**

```csharp
protected override Status OnStart()
```

```csharp
protected override Status OnUpdate()
```

```csharp
protected abstract Progress Begin(Customer customer)
```

Called as the node starts. Return Running to be ticked until done.

```csharp
protected virtual Progress Tick(Customer customer)
```

## EnterShopAction

```csharp
public partial class EnterShopAction : CustomerAction
```

Source: [EnterShopAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/EnterShopAction.cs)

Customer graph node: enter shop.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## GiveUpAction

```csharp
public partial class GiveUpAction : CustomerAction
```

Source: [GiveUpAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/GiveUpAction.cs)

Customer graph node: give up.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

## GoToWantAction

```csharp
public partial class GoToWantAction : CustomerAction
```

Source: [GoToWantAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/GoToWantAction.cs)

Customer graph node: go to want.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## HasGoodsAction

```csharp
public partial class HasGoodsAction : CustomerAction
```

Source: [HasGoodsAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/HasGoodsAction.cs)

Customer graph node: has goods.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

## LeaveAction

```csharp
public partial class LeaveAction : CustomerAction
```

Source: [LeaveAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/LeaveAction.cs)

Customer graph node: leave.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## NextWantAction

```csharp
public partial class NextWantAction : CustomerAction
```

Source: [NextWantAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/NextWantAction.cs)

Customer graph node: next want.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

## PayAction

```csharp
public partial class PayAction : CustomerAction
```

Source: [PayAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/PayAction.cs)

Customer graph node: pay.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## QueueAtTillAction

```csharp
public partial class QueueAtTillAction : CustomerAction
```

Source: [QueueAtTillAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/QueueAtTillAction.cs)

Customer graph node: queue at till.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## SkipWantAction

```csharp
public partial class SkipWantAction : CustomerAction
```

Source: [SkipWantAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/SkipWantAction.cs)

Customer graph node: skip want.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

## TakeProductAction

```csharp
public partial class TakeProductAction : CustomerAction
```

Source: [TakeProductAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/TakeProductAction.cs)

Customer graph node: take product.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## UnloadAction

```csharp
public partial class UnloadAction : CustomerAction
```

Source: [UnloadAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/UnloadAction.cs)

Customer graph node: unload onto counter.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## WaitForFishAction

```csharp
public partial class WaitForFishAction : CustomerAction
```

Source: [WaitForFishAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/WaitForFishAction.cs)

Customer graph node: wait for fish.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## WaitForScanningAction

```csharp
public partial class WaitForScanningAction : CustomerAction
```

Source: [WaitForScanningAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/WaitForScanningAction.cs)

Customer graph node: wait for scanning.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

```csharp
protected override Progress Tick(Customer customer)
```

## WantsFishAction

```csharp
public partial class WantsFishAction : CustomerAction
```

Source: [WantsFishAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/WantsFishAction.cs)

Customer graph node: wants a fish.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```

## WantsProductAction

```csharp
public partial class WantsProductAction : CustomerAction
```

Source: [WantsProductAction.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Nodes/WantsProductAction.cs)

Customer graph node: wants a product.

**Methods**

```csharp
protected override Progress Begin(Customer customer)
```
