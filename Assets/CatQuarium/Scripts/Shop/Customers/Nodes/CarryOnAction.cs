using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: carry on.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Carry on", story: "Carry on", category: "Action/Customer",
        id: "7cdb3c03f24c5e43713c3c6bc207c9ea")]
    public partial class CarryOnAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return Progress.Done;
        }
    }
}
