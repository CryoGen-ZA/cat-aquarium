using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: enter shop.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Enter shop", story: "Enter shop", category: "Action/Customer",
        id: "56249f20b4baa1155ef24332a78f5f89")]
    public partial class EnterShopAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginEnter();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickEnter();
        }
    }
}
