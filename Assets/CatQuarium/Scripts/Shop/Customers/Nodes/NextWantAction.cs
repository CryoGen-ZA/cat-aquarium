using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: next want.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Next want", story: "Next want", category: "Action/Customer",
        id: "93eb2e274a0da072de44d5557c41913c")]
    public partial class NextWantAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.NextWant();
        }
    }
}
