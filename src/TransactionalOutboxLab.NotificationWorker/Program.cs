using TransactionalOutboxLab.NotificationWorker;
using TransactionalOutboxLab.NotificationWorker.Messaging;
using TransactionalOutboxLab.NotificationWorker.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMQ"));

builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<NotificationService>();

var host = builder.Build();

host.Run();