using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: go to want.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Go to want", story: "Go to want", category: "Action/Customer",
        id: "28b6660aa721d7d43d04a7e9949ae9e5")]
    public partial class GoToWantAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginGoToWant();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickGoToWant();
        }
    }
}
