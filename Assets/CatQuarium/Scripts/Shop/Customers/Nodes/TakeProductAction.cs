using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: take product.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Take product", story: "Take product", category: "Action/Customer",
        id: "c43b22cccfd3ef2209c2a1b31955cf53")]
    public partial class TakeProductAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginTake();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickTake();
        }
    }
}
