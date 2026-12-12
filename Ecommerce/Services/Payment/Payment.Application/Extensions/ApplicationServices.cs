using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Behaviour;

namespace Payment.Application.Extensions
{
    public static class ApplicationServices
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services)
        {
            // Identify the current Application assembly.
            var assembly =
                typeof(ApplicationServices).Assembly;

            // Automatically register all MediatR handlers
            // available in the Application project.
            services.AddMediatR(configuration =>
            {
                configuration.RegisterServicesFromAssembly(
                    assembly);
            });

            // Automatically register all FluentValidation
            // validators from the Application assembly.
            services.AddValidatorsFromAssembly(assembly);

            // Register exception handling first so that it
            // wraps the remaining MediatR pipeline.
            services.AddTransient(
                typeof(IPipelineBehavior<,>),
                typeof(UnhandledExceptionBehaviour<,>));

            // Validate requests before executing their handlers.
            services.AddTransient(
                typeof(IPipelineBehavior<,>),
                typeof(ValidationBehaviour<,>));

            return services;
        }
    }
}