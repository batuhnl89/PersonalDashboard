# PersonalDashboard



A personal productivity desktop application designed to help users manage daily tasks, long-term goals, habits, and personal notes in a unified workspace.



Built with C#, WPF, and .NET 8 using the MVVM architectural pattern and SQLite for local data storage.



## Project Status



**Currently in development.**



The core modules are implemented, but the application is still undergoing development, testing, and refinement.



## Features



### Overview

- Real-time clock and daily timeline

- Top three daily priorities

- Task statistics and progress tracking

- Recent activity overview

- Integrated summaries of notes, goals, and habits



### Tasks

- Weekly Kanban-style task planner

- Task creation, editing, and deletion

- Priority management

- Calendar and week navigation

- Completion tracking and weekly statistics



### Notes

- Personal note management

- Note search

- Pinned notes



### Daily Habits

- Daily habit tracking

- Daily and weekly completion statistics

- Current and best streak tracking

- 30-day activity heatmap



### Goals

- Long-term goal management

- Goal filtering and sorting

- Manual and automatic progress tracking

- Linked tasks

- Milestone tracking



## Technologies



| Technology | Purpose |

|---|---|

| C# | Application development |

| .NET 8 | Application framework |

| WPF | Desktop user interface |

| XAML | Interface design |

| MVVM | Application architecture |

| Entity Framework Core | Data access |

| SQLite | Local database |

| LINQ | Data querying |



## Project Structure



```text

PersonalDashboard/

├── Assets/

├── Commands/

├── Converters/

├── Data/

├── Dialogs/

├── Helpers/

├── Models/

├── Services/

├── Themes/

├── ViewModels/

└── Views/

```



## Getting Started



### Requirements



- Windows

- .NET 8 SDK

- Visual Studio 2022 with the .NET desktop development workload (recommended)



### Installation



Clone the repository:



```bash

git clone https://github.com/batuhnl89/PersonalDashboard.git

```



Navigate to the project directory:



```bash

cd PersonalDashboard

```



Restore dependencies:



```bash

dotnet restore

```



Build the application:



```bash

dotnet build PersonalDashboard.sln

```



Run the application:



```bash

dotnet run --project PersonalDashboard/PersonalDashboard.csproj

```



The local SQLite database is automatically created on the first launch. No external database server is required.



## Data Storage



Application data is stored locally in:



```text

%LOCALAPPDATA%\\PersonalDashboard\\

```



Personal databases and backup files are excluded from version control.



## Known Limitations



- The settings module is not yet functional.

- Nullable reference type warnings remain in the codebase.

- Database error handling requires further improvement.

- Additional functional testing and UI refinements are needed.



## Roadmap



- [x] Overview dashboard

- [x] Weekly task management

- [x] Personal notes

- [x] Daily habit tracking

- [x] Goal and milestone management

- [x] Local database integration

- [ ] Functional settings module

- [ ] Code quality improvements

- [ ] Improved error handling

- [ ] Automated testing

- [ ] Application screenshots

- [ ] Stable v1.0 release



## About the Project



PersonalDashboard is a personal software engineering project focused on developing practical experience in desktop application development, object-oriented programming, software architecture, database management, and user interface design.


