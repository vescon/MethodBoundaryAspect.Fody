using MethodBoundaryAspect.Fody.Attributes;
using MethodBoundaryAspect.Fody.RuntimeTests.Aspects;

namespace MethodBoundaryAspect.Fody.RuntimeTests.Targets
{
    // the aspect of the class skips properties, so the aspect of the property is the only one there and the only one
    // which needs an order index
    [SkippedOrder]
    public class SkippedOrderMethods
    {
        [PlainOrder, AspectOrderIndex(typeof(PlainOrderAttribute), 1)]
        public int Property { get; set; }

        public void Method()
        {
        }
    }
}
