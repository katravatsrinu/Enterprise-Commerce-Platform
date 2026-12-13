namespace Payment.Infrastructure.Settings
{
    public class RabbitMqSettings
    {
        // RabbitMQ broker hostname.
        public string Host { get; set; } = "localhost";

        // Default AMQP messaging port.
        public ushort Port { get; set; } = 5672;

        // Virtual hosts provide logical isolation
        // between RabbitMQ applications.
        public string VirtualHost { get; set; } = "/";

        // Default credentials for local development only.
        public string UserName { get; set; } = "guest";

        public string Password { get; set; } = "guest";
    }
}