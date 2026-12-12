// SaigonBite OFDH - author 524V0004 | Team F6
using OFDH.DataAccess;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o => { o.Cookie.HttpOnly = true; o.Cookie.IsEssential = true; o.IdleTimeout = TimeSpan.FromMinutes(60); });
builder.Services.AddSingleton<Db>();
builder.Services.AddSingleton<HubDA>();
builder.Services.AddSingleton<OrderDA>();
builder.Services.AddSingleton<PaymentDA>();
builder.Services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();
builder.Services.AddSingleton<BrandDA>();        // UC3
builder.Services.AddSingleton<MenuItemDA>();     // UC3 and UC1
builder.Services.AddSingleton<CustomerDA>();     // UC1
builder.Services.AddSingleton<VoucherDA>();      // UC1
builder.Services.AddSingleton<SettingDA>();      // UC1, UC4
builder.Services.AddSingleton<ReportDA>();       // UC4

var app = builder.Build();
app.UseRouting();
app.UseSession();
app.MapControllerRoute(name: "default", pattern: "{controller=PlaceOrder}/{action=Index}/{id?}");
app.Run();
