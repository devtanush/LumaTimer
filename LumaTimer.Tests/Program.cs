using LumaTimer;
int tests=0;
void Check(bool condition,string message){if(!condition)throw new Exception(message);Console.WriteLine("PASS "+message);tests++;}
TimeSpan now=TimeSpan.Zero;
var t=new CountdownTimer(TimeSpan.FromSeconds(65),()=>now);
Check(t.Display=="01:05","initial duration");
t.Start();now+=TimeSpan.FromMilliseconds(1234);
Check(t.Display=="01:04","ceil display");
t.Pause();var left=t.Remaining;now+=TimeSpan.FromMinutes(10);
Check(t.Remaining==left,"pause preserves fractional time");
t.Start();now+=TimeSpan.FromSeconds(3);
Check(t.Remaining==left-TimeSpan.FromSeconds(3),"resume exact time");
t.Restart();Check(!t.Running&&t.Display=="01:05","restart stops and restores");
t.Configure(TimeSpan.FromSeconds(2));t.Start();now+=TimeSpan.FromHours(2);
Check(t.CheckCompletion()&&t.Finished&&t.Display=="00:00","delayed tick completes accurately");
Check(!t.CheckCompletion(),"completion event fires once");
t.Start();Check(t.Running&&!t.Finished&&t.Display=="00:02","restart after completion");
t.Configure(TimeSpan.FromSeconds(5999));Check(t.Display=="99:59"&&!t.Running,"max configuration");
try{t.Configure(TimeSpan.Zero);throw new Exception("zero accepted");}catch(ArgumentOutOfRangeException){Check(true,"zero rejected");}
Console.WriteLine($"{tests} passed");