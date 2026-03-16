using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using ReleaseTrackerWeb.Models;

namespace ReleaseTrackerWeb.Data
{
    public class DatabaseContext
    {
        private readonly SqliteConnection _connection;
        private readonly string _databasePath;

        public DatabaseContext()
        {
            var dbPath = Environment.GetEnvironmentVariable("RELEASE_TRACKER_DB_PATH");
            
            if (!string.IsNullOrEmpty(dbPath))
            {
                var directory = Path.GetDirectoryName(dbPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                _databasePath = dbPath;
            }
            else
            {
                var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var appFolder = Path.Combine(appDataPath, "ReleaseTracker");
                Directory.CreateDirectory(appFolder);
                _databasePath = Path.Combine(appFolder, "ReleaseTracker.db");
            }
            
            _connection = new SqliteConnection($"Data Source={_databasePath}");
            _connection.Open();
            
            InitializeDatabase();
        }

        public string DatabasePath => _databasePath;

        private void InitializeDatabase()
        {
            var createTablesScript = @"
                CREATE TABLE IF NOT EXISTS Developers (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL UNIQUE,
                    Active INTEGER NOT NULL DEFAULT 1
                );

                CREATE TABLE IF NOT EXISTS Testers (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL UNIQUE,
                    Active INTEGER NOT NULL DEFAULT 1
                );

                CREATE TABLE IF NOT EXISTS ReleaseStatuses (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL UNIQUE,
                    IsGo INTEGER NOT NULL,
                    Active INTEGER NOT NULL DEFAULT 1
                );

                CREATE TABLE IF NOT EXISTS Applications (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL UNIQUE,
                    Active INTEGER NOT NULL DEFAULT 1
                );

                CREATE TABLE IF NOT EXISTS ReleaseItems (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SprintNumber INTEGER,
                    WorkItemId TEXT NOT NULL,
                    WorkItemUrl TEXT,
                    Title TEXT NOT NULL,
                    DeveloperId INTEGER,
                    TesterId INTEGER,
                    StatusId INTEGER,
                    ApplicationId INTEGER,
                    Notes TEXT,
                    About TEXT,
                    ReleaseDate TEXT,
                    CreatedDate TEXT NOT NULL DEFAULT (datetime('now')),
                    ModifiedDate TEXT NOT NULL DEFAULT (datetime('now')),
                    
                    FOREIGN KEY (DeveloperId) REFERENCES Developers(Id),
                    FOREIGN KEY (TesterId) REFERENCES Testers(Id),
                    FOREIGN KEY (StatusId) REFERENCES ReleaseStatuses(Id),
                    FOREIGN KEY (ApplicationId) REFERENCES Applications(Id)
                );

                CREATE INDEX IF NOT EXISTS IX_ReleaseItems_SprintNumber ON ReleaseItems(SprintNumber);
                CREATE INDEX IF NOT EXISTS IX_ReleaseItems_WorkItemId ON ReleaseItems(WorkItemId);
                CREATE INDEX IF NOT EXISTS IX_ReleaseItems_StatusId ON ReleaseItems(StatusId);
                CREATE INDEX IF NOT EXISTS IX_ReleaseItems_DeveloperId ON ReleaseItems(DeveloperId);
                CREATE INDEX IF NOT EXISTS IX_ReleaseItems_TesterId ON ReleaseItems(TesterId);

                CREATE TABLE IF NOT EXISTS ReleasePlans (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SprintNumber INTEGER,
                    RollbackPlan TEXT,
                    AdditionalNotes TEXT,
                    IsHardened INTEGER NOT NULL DEFAULT 0,
                    ReleaseDate TEXT,
                    CreatedDate TEXT NOT NULL DEFAULT (datetime('now')),
                    ModifiedDate TEXT NOT NULL DEFAULT (datetime('now'))
                );

                CREATE TABLE IF NOT EXISTS ReleasePlanApplications (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ReleasePlanId INTEGER NOT NULL,
                    ApplicationId INTEGER NOT NULL,
                    PlannedStartTime TEXT,
                    DeploymentDurationMinutes INTEGER,
                    SupportPersonnel TEXT,
                    
                    FOREIGN KEY (ReleasePlanId) REFERENCES ReleasePlans(Id) ON DELETE CASCADE,
                    FOREIGN KEY (ApplicationId) REFERENCES Applications(Id)
                );

                CREATE INDEX IF NOT EXISTS IX_ReleasePlans_SprintNumber ON ReleasePlans(SprintNumber);
                CREATE INDEX IF NOT EXISTS IX_ReleasePlanApplications_ReleasePlanId ON ReleasePlanApplications(ReleasePlanId);
            ";

            using (var command = _connection.CreateCommand())
            {
                command.CommandText = createTablesScript;
                command.ExecuteNonQuery();
            }

            MigrateAddReleaseDateColumn();
            MigrateAddAboutColumn();
            MigrateAddApplicationIdColumn();
            MigrateAddIsHardenedColumn();
            MigrateAddReleasePlanReleaseDateColumn();
            MigrateAddReleasePlanApplicationRollbackPlanColumn();
            MigrateAddReleasePlanApplicationDowntimeColumn();
            
            InitializeDefaultStatuses();
        }

        private void MigrateAddReleaseDateColumn()
        {
            try
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "SELECT ReleaseDate FROM ReleaseItems LIMIT 1";
                    command.ExecuteScalar();
                }
            }
            catch
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "ALTER TABLE ReleaseItems ADD COLUMN ReleaseDate TEXT";
                    command.ExecuteNonQuery();
                }
            }
        }

        private void MigrateAddAboutColumn()
        {
            try
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "SELECT About FROM ReleaseItems LIMIT 1";
                    command.ExecuteScalar();
                }
            }
            catch
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "ALTER TABLE ReleaseItems ADD COLUMN About TEXT";
                    command.ExecuteNonQuery();
                }
            }
        }

        private void MigrateAddApplicationIdColumn()
        {
            try
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "SELECT ApplicationId FROM ReleaseItems LIMIT 1";
                    command.ExecuteScalar();
                }
            }
            catch
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "ALTER TABLE ReleaseItems ADD COLUMN ApplicationId INTEGER";
                    command.ExecuteNonQuery();
                }
            }
        }

        private void MigrateAddIsHardenedColumn()
        {
            try
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "SELECT IsHardened FROM ReleasePlans LIMIT 1";
                    command.ExecuteScalar();
                }
            }
            catch
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "ALTER TABLE ReleasePlans ADD COLUMN IsHardened INTEGER NOT NULL DEFAULT 0";
                    command.ExecuteNonQuery();
                }
            }
        }

        private void MigrateAddReleasePlanReleaseDateColumn()
        {
            try
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "SELECT ReleaseDate FROM ReleasePlans LIMIT 1";
                    command.ExecuteScalar();
                }
            }
            catch
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "ALTER TABLE ReleasePlans ADD COLUMN ReleaseDate TEXT";
                    command.ExecuteNonQuery();
                }
            }
        }

        private void MigrateAddReleasePlanApplicationRollbackPlanColumn()
        {
            try
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "SELECT RollbackPlan FROM ReleasePlanApplications LIMIT 1";
                    command.ExecuteScalar();
                }
            }
            catch
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "ALTER TABLE ReleasePlanApplications ADD COLUMN RollbackPlan TEXT";
                    command.ExecuteNonQuery();
                }
            }
        }

        private void MigrateAddReleasePlanApplicationDowntimeColumn()
        {
            try
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "SELECT Downtime FROM ReleasePlanApplications LIMIT 1";
                    command.ExecuteScalar();
                }
            }
            catch
            {
                using (var command = _connection.CreateCommand())
                {
                    command.CommandText = "ALTER TABLE ReleasePlanApplications ADD COLUMN Downtime TEXT";
                    command.ExecuteNonQuery();
                }
            }
        }

        private void InitializeDefaultStatuses()
        {
            var checkCommand = _connection.CreateCommand();
            checkCommand.CommandText = "SELECT COUNT(*) FROM ReleaseStatuses";
            var count = (long)checkCommand.ExecuteScalar()!;

            if (count == 0)
            {
                var insertCommand = _connection.CreateCommand();
                insertCommand.CommandText = @"
                    INSERT INTO ReleaseStatuses (Name, IsGo, Active) VALUES 
                    ('Go', 1, 1),
                    ('No-Go', 0, 1),
                    ('Pending Review', 0, 1),
                    ('Blocked', 0, 1);
                ";
                insertCommand.ExecuteNonQuery();
            }
        }

        #region Developers

        public List<Developer> GetAllDevelopers()
        {
            var developers = new List<Developer>();
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "SELECT Id, Name, Active FROM Developers ORDER BY Name";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        developers.Add(new Developer
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Active = reader.GetInt32(2) == 1
                        });
                    }
                }
            }
            return developers;
        }

        public void AddDeveloper(Developer developer)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Developers (Name, Active) VALUES (@Name, @Active); SELECT last_insert_rowid();";
                command.Parameters.AddWithValue("@Name", developer.Name);
                command.Parameters.AddWithValue("@Active", developer.Active ? 1 : 0);
                developer.Id = Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void UpdateDeveloper(Developer developer)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "UPDATE Developers SET Name = @Name, Active = @Active WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", developer.Id);
                command.Parameters.AddWithValue("@Name", developer.Name);
                command.Parameters.AddWithValue("@Active", developer.Active ? 1 : 0);
                command.ExecuteNonQuery();
            }
        }

        public void DeleteDeveloper(int id)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM Developers WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        #endregion

        #region Testers

        public List<Tester> GetAllTesters()
        {
            var testers = new List<Tester>();
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "SELECT Id, Name, Active FROM Testers ORDER BY Name";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        testers.Add(new Tester
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Active = reader.GetInt32(2) == 1
                        });
                    }
                }
            }
            return testers;
        }

        public void AddTester(Tester tester)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Testers (Name, Active) VALUES (@Name, @Active); SELECT last_insert_rowid();";
                command.Parameters.AddWithValue("@Name", tester.Name);
                command.Parameters.AddWithValue("@Active", tester.Active ? 1 : 0);
                tester.Id = Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void UpdateTester(Tester tester)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "UPDATE Testers SET Name = @Name, Active = @Active WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", tester.Id);
                command.Parameters.AddWithValue("@Name", tester.Name);
                command.Parameters.AddWithValue("@Active", tester.Active ? 1 : 0);
                command.ExecuteNonQuery();
            }
        }

        public void DeleteTester(int id)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM Testers WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        #endregion

        #region ReleaseStatuses

        public List<ReleaseStatus> GetAllReleaseStatuses()
        {
            var statuses = new List<ReleaseStatus>();
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "SELECT Id, Name, IsGo, Active FROM ReleaseStatuses ORDER BY Name";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        statuses.Add(new ReleaseStatus
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            IsGo = reader.GetInt32(2) == 1,
                            Active = reader.GetInt32(3) == 1
                        });
                    }
                }
            }
            return statuses;
        }

        public void AddReleaseStatus(ReleaseStatus status)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO ReleaseStatuses (Name, IsGo, Active) VALUES (@Name, @IsGo, @Active); SELECT last_insert_rowid();";
                command.Parameters.AddWithValue("@Name", status.Name);
                command.Parameters.AddWithValue("@IsGo", status.IsGo ? 1 : 0);
                command.Parameters.AddWithValue("@Active", status.Active ? 1 : 0);
                status.Id = Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void UpdateReleaseStatus(ReleaseStatus status)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "UPDATE ReleaseStatuses SET Name = @Name, IsGo = @IsGo, Active = @Active WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", status.Id);
                command.Parameters.AddWithValue("@Name", status.Name);
                command.Parameters.AddWithValue("@IsGo", status.IsGo ? 1 : 0);
                command.Parameters.AddWithValue("@Active", status.Active ? 1 : 0);
                command.ExecuteNonQuery();
            }
        }

        public void DeleteReleaseStatus(int id)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM ReleaseStatuses WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        #endregion

        #region Applications

        public List<Application> GetAllApplications()
        {
            var applications = new List<Application>();
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "SELECT Id, Name, Active FROM Applications ORDER BY Name";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        applications.Add(new Application
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Active = reader.GetInt32(2) == 1
                        });
                    }
                }
            }
            return applications;
        }

        public void AddApplication(Application application)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Applications (Name, Active) VALUES (@Name, @Active); SELECT last_insert_rowid();";
                command.Parameters.AddWithValue("@Name", application.Name);
                command.Parameters.AddWithValue("@Active", application.Active ? 1 : 0);
                application.Id = Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void UpdateApplication(Application application)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "UPDATE Applications SET Name = @Name, Active = @Active WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", application.Id);
                command.Parameters.AddWithValue("@Name", application.Name);
                command.Parameters.AddWithValue("@Active", application.Active ? 1 : 0);
                command.ExecuteNonQuery();
            }
        }

        public void DeleteApplication(int id)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM Applications WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        #endregion

        #region ReleaseItems

        public List<ReleaseItem> GetAllReleaseItems()
        {
            var items = new List<ReleaseItem>();
            var developers = GetAllDevelopers().ToDictionary(d => d.Id);
            var testers = GetAllTesters().ToDictionary(t => t.Id);
            var statuses = GetAllReleaseStatuses().ToDictionary(s => s.Id);
            var applications = GetAllApplications().ToDictionary(a => a.Id);

            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT Id, SprintNumber, WorkItemId, WorkItemUrl, Title, 
                           DeveloperId, TesterId, StatusId, ApplicationId, Notes, About, ReleaseDate
                    FROM ReleaseItems
                    ORDER BY SprintNumber DESC, Id DESC";
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var item = new ReleaseItem
                        {
                            Id = reader.GetInt32(0),
                            SprintNumber = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                            WorkItemId = reader.GetString(2),
                            WorkItemUrl = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            Title = reader.GetString(4),
                            DeveloperId = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                            TesterId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                            StatusId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                            ApplicationId = reader.IsDBNull(8) ? null : reader.GetInt32(8),
                            Notes = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
                            About = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
                            ReleaseDate = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11))
                        };

                        if (item.DeveloperId.HasValue && developers.ContainsKey(item.DeveloperId.Value))
                            item.Developer = developers[item.DeveloperId.Value];
                        
                        if (item.TesterId.HasValue && testers.ContainsKey(item.TesterId.Value))
                            item.Tester = testers[item.TesterId.Value];
                        
                        if (item.StatusId.HasValue && statuses.ContainsKey(item.StatusId.Value))
                            item.Status = statuses[item.StatusId.Value];
                        
                        if (item.ApplicationId.HasValue && applications.ContainsKey(item.ApplicationId.Value))
                            item.Application = applications[item.ApplicationId.Value];

                        items.Add(item);
                    }
                }
            }
            return items;
        }

        public void AddReleaseItem(ReleaseItem item)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    INSERT INTO ReleaseItems 
                    (SprintNumber, WorkItemId, WorkItemUrl, Title, DeveloperId, TesterId, StatusId, ApplicationId, Notes, About, ReleaseDate)
                    VALUES 
                    (@SprintNumber, @WorkItemId, @WorkItemUrl, @Title, @DeveloperId, @TesterId, @StatusId, @ApplicationId, @Notes, @About, @ReleaseDate);
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@SprintNumber", item.SprintNumber.HasValue ? item.SprintNumber.Value : DBNull.Value);
                command.Parameters.AddWithValue("@WorkItemId", item.WorkItemId);
                command.Parameters.AddWithValue("@WorkItemUrl", string.IsNullOrEmpty(item.WorkItemUrl) ? DBNull.Value : item.WorkItemUrl);
                command.Parameters.AddWithValue("@Title", item.Title);
                command.Parameters.AddWithValue("@DeveloperId", item.DeveloperId.HasValue ? item.DeveloperId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@TesterId", item.TesterId.HasValue ? item.TesterId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@StatusId", item.StatusId.HasValue ? item.StatusId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@ApplicationId", item.ApplicationId.HasValue ? item.ApplicationId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@Notes", string.IsNullOrEmpty(item.Notes) ? DBNull.Value : item.Notes);
                command.Parameters.AddWithValue("@About", string.IsNullOrEmpty(item.About) ? DBNull.Value : item.About);
                command.Parameters.AddWithValue("@ReleaseDate", item.ReleaseDate.HasValue ? item.ReleaseDate.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                
                item.Id = Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void UpdateReleaseItem(ReleaseItem item)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    UPDATE ReleaseItems SET 
                        SprintNumber = @SprintNumber,
                        WorkItemId = @WorkItemId,
                        WorkItemUrl = @WorkItemUrl,
                        Title = @Title,
                        DeveloperId = @DeveloperId,
                        TesterId = @TesterId,
                        StatusId = @StatusId,
                        ApplicationId = @ApplicationId,
                        Notes = @Notes,
                        About = @About,
                        ReleaseDate = @ReleaseDate,
                        ModifiedDate = datetime('now')
                    WHERE Id = @Id";
                
                command.Parameters.AddWithValue("@Id", item.Id);
                command.Parameters.AddWithValue("@SprintNumber", item.SprintNumber.HasValue ? item.SprintNumber.Value : DBNull.Value);
                command.Parameters.AddWithValue("@WorkItemId", item.WorkItemId);
                command.Parameters.AddWithValue("@WorkItemUrl", string.IsNullOrEmpty(item.WorkItemUrl) ? DBNull.Value : item.WorkItemUrl);
                command.Parameters.AddWithValue("@Title", item.Title);
                command.Parameters.AddWithValue("@DeveloperId", item.DeveloperId.HasValue ? item.DeveloperId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@TesterId", item.TesterId.HasValue ? item.TesterId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@StatusId", item.StatusId.HasValue ? item.StatusId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@ApplicationId", item.ApplicationId.HasValue ? item.ApplicationId.Value : DBNull.Value);
                command.Parameters.AddWithValue("@Notes", string.IsNullOrEmpty(item.Notes) ? DBNull.Value : item.Notes);
                command.Parameters.AddWithValue("@About", string.IsNullOrEmpty(item.About) ? DBNull.Value : item.About);
                command.Parameters.AddWithValue("@ReleaseDate", item.ReleaseDate.HasValue ? item.ReleaseDate.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                
                command.ExecuteNonQuery();
            }
        }

        public void DeleteReleaseItem(int id)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM ReleaseItems WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        #endregion

        #region ReleasePlans

        public List<ReleasePlan> GetAllReleasePlans()
        {
            var plans = new List<ReleasePlan>();
            var applications = GetAllApplications().ToDictionary(a => a.Id);

            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT Id, SprintNumber, RollbackPlan, AdditionalNotes, IsHardened, ReleaseDate, CreatedDate, ModifiedDate
                    FROM ReleasePlans
                    ORDER BY ReleaseDate DESC, SprintNumber DESC, Id DESC";
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var plan = new ReleasePlan
                        {
                            Id = reader.GetInt32(0),
                            SprintNumber = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                            RollbackPlan = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                            AdditionalNotes = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            IsHardened = reader.GetInt32(4) == 1,
                            ReleaseDate = reader.IsDBNull(5) ? null : DateTime.Parse(reader.GetString(5)),
                            CreatedDate = DateTime.Parse(reader.GetString(6)),
                            ModifiedDate = DateTime.Parse(reader.GetString(7))
                        };
                        plan.Applications = GetReleasePlanApplications(plan.Id, applications);
                        plans.Add(plan);
                    }
                }
            }
            return plans;
        }

        public List<ReleasePlanApplication> GetReleasePlanApplications(int releasePlanId, Dictionary<int, Application>? applications = null)
        {
            var apps = new List<ReleasePlanApplication>();
            if (applications == null)
            {
                applications = GetAllApplications().ToDictionary(a => a.Id);
            }

            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT Id, ReleasePlanId, ApplicationId, PlannedStartTime, DeploymentDurationMinutes, SupportPersonnel, Downtime, RollbackPlan
                    FROM ReleasePlanApplications
                    WHERE ReleasePlanId = @ReleasePlanId";
                command.Parameters.AddWithValue("@ReleasePlanId", releasePlanId);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var app = new ReleasePlanApplication
                        {
                            Id = reader.GetInt32(0),
                            ReleasePlanId = reader.GetInt32(1),
                            ApplicationId = reader.GetInt32(2),
                            PlannedStartTime = reader.IsDBNull(3) ? null : TimeOnly.Parse(reader.GetString(3)),
                            DeploymentDurationMinutes = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                            SupportPersonnel = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                            Downtime = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                            RollbackPlan = reader.IsDBNull(7) ? string.Empty : reader.GetString(7)
                        };
                        
                        if (applications.ContainsKey(app.ApplicationId))
                        {
                            app.Application = applications[app.ApplicationId];
                        }
                        
                        apps.Add(app);
                    }
                }
            }
            return apps;
        }

        public void AddReleasePlan(ReleasePlan plan)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    INSERT INTO ReleasePlans (SprintNumber, RollbackPlan, AdditionalNotes, IsHardened, ReleaseDate)
                    VALUES (@SprintNumber, @RollbackPlan, @AdditionalNotes, @IsHardened, @ReleaseDate);
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@SprintNumber", plan.SprintNumber.HasValue ? plan.SprintNumber.Value : DBNull.Value);
                command.Parameters.AddWithValue("@RollbackPlan", string.IsNullOrEmpty(plan.RollbackPlan) ? DBNull.Value : plan.RollbackPlan);
                command.Parameters.AddWithValue("@AdditionalNotes", string.IsNullOrEmpty(plan.AdditionalNotes) ? DBNull.Value : plan.AdditionalNotes);
                command.Parameters.AddWithValue("@IsHardened", plan.IsHardened ? 1 : 0);
                command.Parameters.AddWithValue("@ReleaseDate", plan.ReleaseDate.HasValue ? plan.ReleaseDate.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                
                plan.Id = Convert.ToInt32(command.ExecuteScalar());
            }

            foreach (var app in plan.Applications)
            {
                app.ReleasePlanId = plan.Id;
                AddReleasePlanApplication(app);
            }
        }

        public void AddReleasePlanApplication(ReleasePlanApplication app)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    INSERT INTO ReleasePlanApplications (ReleasePlanId, ApplicationId, PlannedStartTime, DeploymentDurationMinutes, SupportPersonnel, Downtime, RollbackPlan)
                    VALUES (@ReleasePlanId, @ApplicationId, @PlannedStartTime, @DeploymentDurationMinutes, @SupportPersonnel, @Downtime, @RollbackPlan);
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@ReleasePlanId", app.ReleasePlanId);
                command.Parameters.AddWithValue("@ApplicationId", app.ApplicationId);
                command.Parameters.AddWithValue("@PlannedStartTime", app.PlannedStartTime.HasValue ? app.PlannedStartTime.Value.ToString() : DBNull.Value);
                command.Parameters.AddWithValue("@DeploymentDurationMinutes", app.DeploymentDurationMinutes.HasValue ? app.DeploymentDurationMinutes.Value : DBNull.Value);
                command.Parameters.AddWithValue("@SupportPersonnel", string.IsNullOrEmpty(app.SupportPersonnel) ? DBNull.Value : app.SupportPersonnel);
                command.Parameters.AddWithValue("@Downtime", string.IsNullOrEmpty(app.Downtime) ? DBNull.Value : app.Downtime);
                command.Parameters.AddWithValue("@RollbackPlan", string.IsNullOrEmpty(app.RollbackPlan) ? DBNull.Value : app.RollbackPlan);
                
                app.Id = Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void UpdateReleasePlan(ReleasePlan plan)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    UPDATE ReleasePlans SET 
                        SprintNumber = @SprintNumber,
                        RollbackPlan = @RollbackPlan,
                        AdditionalNotes = @AdditionalNotes,
                        IsHardened = @IsHardened,
                        ReleaseDate = @ReleaseDate,
                        ModifiedDate = datetime('now')
                    WHERE Id = @Id";
                
                command.Parameters.AddWithValue("@Id", plan.Id);
                command.Parameters.AddWithValue("@SprintNumber", plan.SprintNumber.HasValue ? plan.SprintNumber.Value : DBNull.Value);
                command.Parameters.AddWithValue("@RollbackPlan", string.IsNullOrEmpty(plan.RollbackPlan) ? DBNull.Value : plan.RollbackPlan);
                command.Parameters.AddWithValue("@AdditionalNotes", string.IsNullOrEmpty(plan.AdditionalNotes) ? DBNull.Value : plan.AdditionalNotes);
                command.Parameters.AddWithValue("@IsHardened", plan.IsHardened ? 1 : 0);
                command.Parameters.AddWithValue("@ReleaseDate", plan.ReleaseDate.HasValue ? plan.ReleaseDate.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                
                command.ExecuteNonQuery();
            }

            DeleteReleasePlanApplications(plan.Id);
            foreach (var app in plan.Applications)
            {
                app.ReleasePlanId = plan.Id;
                AddReleasePlanApplication(app);
            }
        }

        public void UpdateReleasePlanApplication(ReleasePlanApplication app)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    UPDATE ReleasePlanApplications SET 
                        ApplicationId = @ApplicationId,
                        PlannedStartTime = @PlannedStartTime,
                        DeploymentDurationMinutes = @DeploymentDurationMinutes,
                        SupportPersonnel = @SupportPersonnel,
                        Downtime = @Downtime,
                        RollbackPlan = @RollbackPlan
                    WHERE Id = @Id";
                
                command.Parameters.AddWithValue("@Id", app.Id);
                command.Parameters.AddWithValue("@ApplicationId", app.ApplicationId);
                command.Parameters.AddWithValue("@PlannedStartTime", app.PlannedStartTime.HasValue ? app.PlannedStartTime.Value.ToString() : DBNull.Value);
                command.Parameters.AddWithValue("@DeploymentDurationMinutes", app.DeploymentDurationMinutes.HasValue ? app.DeploymentDurationMinutes.Value : DBNull.Value);
                command.Parameters.AddWithValue("@SupportPersonnel", string.IsNullOrEmpty(app.SupportPersonnel) ? DBNull.Value : app.SupportPersonnel);
                command.Parameters.AddWithValue("@Downtime", string.IsNullOrEmpty(app.Downtime) ? DBNull.Value : app.Downtime);
                command.Parameters.AddWithValue("@RollbackPlan", string.IsNullOrEmpty(app.RollbackPlan) ? DBNull.Value : app.RollbackPlan);
                
                command.ExecuteNonQuery();
            }
        }

        public void DeleteReleasePlan(int id)
        {
            DeleteReleasePlanApplications(id);
            
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM ReleasePlans WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        public void ToggleReleasePlanHardened(int id)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "UPDATE ReleasePlans SET IsHardened = NOT IsHardened, ModifiedDate = datetime('now') WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        public void DeleteReleasePlanApplications(int releasePlanId)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM ReleasePlanApplications WHERE ReleasePlanId = @ReleasePlanId";
                command.Parameters.AddWithValue("@ReleasePlanId", releasePlanId);
                command.ExecuteNonQuery();
            }
        }

        public void DeleteReleasePlanApplication(int id)
        {
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = "DELETE FROM ReleasePlanApplications WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);
                command.ExecuteNonQuery();
            }
        }

        public List<ReleaseItem> GetReleaseItemsBySprint(int sprintNumber)
        {
            var items = new List<ReleaseItem>();
            var developers = GetAllDevelopers().ToDictionary(d => d.Id);
            var testers = GetAllTesters().ToDictionary(t => t.Id);
            var statuses = GetAllReleaseStatuses().ToDictionary(s => s.Id);
            var applications = GetAllApplications().ToDictionary(a => a.Id);

            using (var command = _connection.CreateCommand())
            {
                command.CommandText = @"
                    SELECT Id, SprintNumber, WorkItemId, WorkItemUrl, Title, 
                           DeveloperId, TesterId, StatusId, ApplicationId, Notes, About, ReleaseDate
                    FROM ReleaseItems
                    WHERE SprintNumber = @SprintNumber
                    ORDER BY Id DESC";
                command.Parameters.AddWithValue("@SprintNumber", sprintNumber);
                
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var item = new ReleaseItem
                        {
                            Id = reader.GetInt32(0),
                            SprintNumber = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                            WorkItemId = reader.GetString(2),
                            WorkItemUrl = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            Title = reader.GetString(4),
                            DeveloperId = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                            TesterId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                            StatusId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                            ApplicationId = reader.IsDBNull(8) ? null : reader.GetInt32(8),
                            Notes = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
                            About = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
                            ReleaseDate = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11))
                        };

                        if (item.DeveloperId.HasValue && developers.ContainsKey(item.DeveloperId.Value))
                            item.Developer = developers[item.DeveloperId.Value];
                        
                        if (item.TesterId.HasValue && testers.ContainsKey(item.TesterId.Value))
                            item.Tester = testers[item.TesterId.Value];
                        
                        if (item.StatusId.HasValue && statuses.ContainsKey(item.StatusId.Value))
                            item.Status = statuses[item.StatusId.Value];
                        
                        if (item.ApplicationId.HasValue && applications.ContainsKey(item.ApplicationId.Value))
                            item.Application = applications[item.ApplicationId.Value];

                        items.Add(item);
                    }
                }
            }
            return items;
        }

        #endregion
    }
}
