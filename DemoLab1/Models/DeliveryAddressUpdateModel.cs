namespace DemoLab1.Models
{
    public class DeliveryAddressUpdateModel
    {
        public string DeliveryAddress { get; set; }
    }

    public class CheckoutModel
    {
        public string PaymentMethod { get; set; }
        public string DeliveryAddress { get; set; }
    }
}
