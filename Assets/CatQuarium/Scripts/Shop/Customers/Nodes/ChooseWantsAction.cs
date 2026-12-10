using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: choose wants.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Choose wants", story: "Choose wants", category: "Action/Customer",
        id: "eac9be1eea7132d3c39514127ce675b3")]
    public partial class ChooseWantsAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.ChooseWants();
        }
    }
}
