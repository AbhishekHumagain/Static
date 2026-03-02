using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;

const int startDelay = 5000;
Thread.Sleep(startDelay);

string[] urls = 
[
    "http://localhost:3000/",       // Grafana
    "http://localhost:80/",         // Seq
    "http://localhost:9090/",       // Prometheus
    "http://localhost:16686/"       // Jaeger
];

foreach (var url in urls)
{
    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}