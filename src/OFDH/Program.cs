// SaigonBite OFDH - author 524V0004 | Team F6
using OFDH.DataAccess;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<Db>();
builder.Services.AddSingleton<HubDA>();
builder.Services.AddSingleton<OrderDA>();
builder.Services.AddSingleton<PaymentDA>();
builder.Services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();

var app = builder.Build();
app.UseRouting();
app.MapControllerRoute(name: "default", pattern: "{controller=OrderQueue}/{action=Index}/{id?}");
app.Run();
