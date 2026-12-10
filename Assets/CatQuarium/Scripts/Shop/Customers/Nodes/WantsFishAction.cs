using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: wants a fish.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wants a fish", story: "Wants a fish", category: "Action/Customer",
        id: "6e08e3865a4234c6dce55ef3c6069fea")]
    public partial class WantsFishAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.WantsKind(true);
        }
    }
}
