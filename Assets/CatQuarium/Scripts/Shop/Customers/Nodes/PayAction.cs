using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: pay.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Pay", story: "Pay", category: "Action/Customer",
        id: "8e9f73e0ae2f0a306cd5ba9835332b69")]
    public partial class PayAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginPay();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickPay();
        }
    }
}
