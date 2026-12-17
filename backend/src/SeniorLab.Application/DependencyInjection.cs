using Microsoft.Extensions.DependencyInjection;
using SeniorLab.Application.Abstractions;
using SeniorLab.Application.BatchJobs;
using SeniorLab.Application.Orders;
using SeniorLab.Application.Study;

namespace SeniorLab.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateOrderCommand, OrderDto>, CreateOrderHandler>();
        services.AddScoped<ICommandHandler<CompleteOrderCommand, OrderDto>, CompleteOrderHandler>();
        services.AddScoped<IQueryHandler<GetOrdersQuery, IReadOnlyList<OrderDto>>, GetOrdersHandler>();

        services.AddScoped<ICommandHandler<StartBatchJobCommand, BatchJobDto>, StartBatchJobHandler>();
        services.AddScoped<IQueryHandler<GetBatchJobsQuery, IReadOnlyList<BatchJobDto>>, GetBatchJobsHandler>();

        services.AddScoped<IQueryHandler<GetStudyTopicsQuery, IReadOnlyList<StudyTopicDto>>, GetStudyTopicsHandler>();
        services.AddScoped<ICommandHandler<ToggleStudyTopicCommand, StudyTopicDto>, ToggleStudyTopicHandler>();
        services.AddScoped<ICommandHandler<AddDailyStudyLogCommand, StudyTopicDto>, AddDailyStudyLogHandler>();

        return services;
    }
}
