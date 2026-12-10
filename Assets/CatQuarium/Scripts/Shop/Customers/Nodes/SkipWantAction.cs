using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: skip want.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Skip want", story: "Skip want", category: "Action/Customer",
        id: "c7ea76daf8da8e9d847c50de2ef2077a")]
    public partial class SkipWantAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.SkipWant();
        }
    }
}
