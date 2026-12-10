using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: wants a product.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wants a product", story: "Wants a product", category: "Action/Customer",
        id: "1818a01b0afd54b3e363e36bb0edcdda")]
    public partial class WantsProductAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.WantsKind(false);
        }
    }
}
