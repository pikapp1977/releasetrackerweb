# ReleaseTrackerWeb - Project Context

## Overview
- **Project Type**: Blazor Server Web Application (.NET 9.0)
- **Purpose**: Web-based version of Release Tracker for tracking software release items across sprints
- **Database**: SQLite (shared with WPF version at `%LocalAppData%\ReleaseTracker\ReleaseTracker.db`)
- **Port**: 5000 (configurable via `PORT` environment variable)

## Key Features
- Release Items management with inline editing (Status dropdown, Release Date picker)
- Status indicator with glossy colored circles (green/yellow/red/orange)
- Developer, Tester, Status, and Application management
- PDF report generation using QuestPDF
- Responsive design with Bootstrap 5
- Docker-ready configuration

## Database Schema

### Tables
- **Developers**: Id, Name, Active
- **Testers**: Id, Name, Active
- **ReleaseStatuses**: Id, Name, IsGo, Active
- **Applications**: Id, Name, Active
- **ReleaseItems**: Id, SprintNumber (nullable), WorkItemId, WorkItemUrl, Title, DeveloperId, TesterId, StatusId, ApplicationId, Notes, About, ReleaseDate, CreatedDate, ModifiedDate

## Configuration

### Environment Variables
- `RELEASE_TRACKER_DB_PATH` - Custom database path (optional)
- `PORT` - Server port (default: 5000)

## Pages
- `/` - Release Items list (main page)
- `/developers` - Developer management
- `/testers` - Tester management
- `/statuses` - Status management with preview
- `/applications` - Application management
- `/reports` - Generate PDF release notes
- `/changes` - What's New page

## Key Files
- `Data/DatabaseContext.cs` - SQLite database operations
- `Services/ReportService.cs` - PDF generation with QuestPDF
- `Pages/Index.razor` - Main release items page with inline editing
- `Shared/NavMenu.razor` - Navigation menu

## Visual Style
- Dark purple/blue gradient navbar (matching web-timetracker)
- Bootstrap 5 styling
- Glossy status indicator circles
- Status badge colors: Go (green), No-Go (red), Blocked (orange), Pending Review (yellow)
- Full-width content area with minimal padding

## To Run
```bash
dotnet restore
dotnet run --environment Development
```
Or use `run-web.bat` batch file.
