using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ReleaseTrackerWeb.Data;
using ReleaseTrackerWeb.Models;

namespace ReleaseTrackerWeb.Services
{
    public class ReportService
    {
        private readonly DatabaseContext _database;

        public ReportService(DatabaseContext database)
        {
            _database = database;
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GenerateReleasePlanPdf(int releasePlanId)
        {
            var plans = _database.GetAllReleasePlans();
            var plan = plans.FirstOrDefault(p => p.Id == releasePlanId);
            
            if (plan == null)
            {
                return Array.Empty<byte>();
            }

            var sprintItems = plan.SprintNumber.HasValue 
                ? _database.GetReleaseItemsBySprint(plan.SprintNumber.Value) 
                : new List<ReleaseItem>();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.Letter);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(c => ComposeReleasePlanHeader(c, plan));
                    page.Content().Element(c => ComposeReleasePlanContent(c, plan, sprintItems));
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeReleasePlanHeader(IContainer container, ReleasePlan plan)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("RELEASE PLAN").FontSize(20).Bold();
                        c.Item().Text($"Sprint {plan.SprintNumber?.ToString() ?? "N/A"}").FontSize(14).Bold();
                    });
                    row.ConstantItem(150).AlignRight().Column(c =>
                    {
                        if (plan.ReleaseDate.HasValue)
                        {
                            c.Item().Text($"Release Date: {plan.ReleaseDate.Value:MM/dd/yyyy}").FontSize(11);
                        }
                        c.Item().Text($"Generated: {DateTime.Now:MM/dd/yyyy}").FontSize(10);
                        if (plan.IsHardened)
                        {
                            c.Item().Text("STATUS: HARDENED").FontSize(12).Bold().FontColor(Colors.Red.Medium);
                        }
                    });
                });
                column.Item().PaddingTop(10).LineHorizontal(2).LineColor(Colors.Blue.Darken2);
            });
        }

        private void ComposeReleasePlanContent(IContainer container, ReleasePlan plan, List<ReleaseItem> sprintItems)
        {
            container.PaddingTop(20).Column(column =>
            {
                if (sprintItems.Any())
                {
                    column.Item().Text("RELEASE ITEMS").FontSize(12).Bold();
                    column.Item().PaddingTop(5).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(60);
                            columns.RelativeColumn(3);
                            columns.ConstantColumn(80);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("ID").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Title").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Status").Bold();
                        });

                        foreach (var item in sprintItems)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(item.WorkItemId);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(item.Title);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(item.StatusName);
                        }
                    });
                }

                if (plan.Applications.Any())
                {
                    column.Item().PaddingTop(20).Text("APPLICATIONS TO RELEASE").FontSize(12).Bold();
                    column.Item().PaddingTop(5).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.ConstantColumn(70);
                            columns.ConstantColumn(60);
                            columns.ConstantColumn(80);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Application").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Start Time").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Duration").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Downtime").Bold();
                            header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Support Personnel").Bold();
                        });

                        foreach (var app in plan.Applications)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(app.ApplicationName);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(app.PlannedStartTime?.ToString("h:mm tt") ?? "TBD");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(app.DeploymentDurationMinutes.HasValue ? $"{app.DeploymentDurationMinutes} min" : "TBD");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(string.IsNullOrEmpty(app.Downtime) ? "None" : app.Downtime);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(string.IsNullOrEmpty(app.SupportPersonnel) ? "TBD" : app.SupportPersonnel);
                        }
                    });

                    var appsWithRollback = plan.Applications.Where(a => !string.IsNullOrEmpty(a.RollbackPlan)).ToList();
                    if (appsWithRollback.Any())
                    {
                        column.Item().PaddingTop(15).Text("ROLLBACK PLANS BY APPLICATION").FontSize(12).Bold();
                        foreach (var app in appsWithRollback)
                        {
                            column.Item().PaddingTop(8).Column(appCol =>
                            {
                                appCol.Item().Text(app.ApplicationName).Bold();
                                appCol.Item().PaddingLeft(10).Text(app.RollbackPlan);
                            });
                        }
                    }
                }

                if (!string.IsNullOrEmpty(plan.AdditionalNotes))
                {
                    column.Item().PaddingTop(20).Text("ADDITIONAL NOTES").FontSize(12).Bold();
                    column.Item().PaddingTop(5).Text(plan.AdditionalNotes);
                }
            });
        }

        public void GenerateReleaseNotesReport(int sprintNumber, string outputPath)
        {
            var items = _database.GetAllReleaseItems()
                .Where(i => i.SprintNumber == sprintNumber)
                .Where(i => i.IsGo)
                .OrderBy(i => i.Application?.Name ?? "")
                .ThenBy(i => i.ReleaseDate)
                .ThenBy(i => i.WorkItemId)
                .ToList();

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.Letter);
                    page.Margin(50);
                    page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                    page.Header().Element(ComposeHeader);
                    page.Content().Element(c => ComposeContent(c, items));
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            });

            document.GeneratePdf(outputPath);
        }

        private void ComposeHeader(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Change Management Release Notes").FontSize(20).Bold();
                });

                row.ConstantItem(100).AlignRight().Text($"Date: {DateTime.Now:MM/dd/yyyy}").FontSize(11);
            });
        }

        private void ComposeContent(IContainer container, List<ReleaseItem> items)
        {
            if (!items.Any())
            {
                container.Padding(20).Text("No release items found for the specified sprint.").FontSize(12);
                return;
            }

            var groupedByApplication = items.GroupBy(i => i.Application?.Name ?? "(No Application)");

            container.PaddingTop(20).Column(column =>
            {
                foreach (var applicationGroup in groupedByApplication)
                {
                    column.Item().PaddingTop(10).Text(applicationGroup.Key.ToUpper()).FontSize(14).Bold();

                    var groupedByDate = applicationGroup.GroupBy(i => i.ReleaseDate?.ToString("MM/dd/yyyy") ?? "(No Date)");

                    foreach (var dateGroup in groupedByDate)
                    {
                        column.Item().PaddingTop(8).PaddingLeft(10).Text(dateGroup.Key).FontSize(12).Bold();

                        foreach (var item in dateGroup)
                        {
                            column.Item().PaddingTop(5).PaddingLeft(20).Column(itemColumn =>
                            {
                                itemColumn.Item().Text($"Work Item: {item.WorkItemId}").FontSize(11).Bold();
                                itemColumn.Item().Text($"Title: {item.Title}").FontSize(11);
                                if (!string.IsNullOrWhiteSpace(item.About))
                                {
                                    itemColumn.Item().Text($"About: {item.About}").FontSize(10).Italic();
                                }
                            });
                        }
                    }

                    column.Item().PaddingTop(20);
                }
            });
        }
    }
}