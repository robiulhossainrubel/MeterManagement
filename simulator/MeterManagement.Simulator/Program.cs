using MeterManagement.Simulator;

Console.Title = "Prepaid Electricity Meter Simulator";

var simulator = new MeterSimulator();
await simulator.RunAsync();
