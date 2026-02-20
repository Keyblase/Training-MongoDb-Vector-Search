var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Recommendations_Api>("recommendations-api");

builder.Build().Run();
