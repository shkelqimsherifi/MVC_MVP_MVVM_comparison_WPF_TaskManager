# Architecture and comparability notes

## Experimental intent

The demonstrator is designed to make differences in presentation responsibility visible while holding the task domain and feature set constant. It is not designed to measure performance.

## Shared layers

- `TaskItem` is the shared immutable domain record.
- `ITaskRepository` and `InMemoryTaskRepository` provide identical repository operations.
- `ITaskService` and `TaskApplicationService` expose the same use cases to all three patterns.
- `DemoSeed.Create()` provides the same three initial task records to each isolated service instance.

The app creates one independent service/repository for MVC, another for MVP, and another for MVVM. This avoids one tab changing another tab's data while preserving identical initial conditions.

## MVC variant

`MvcTaskView` implements `IMvcTaskView` and raises events such as `AddRequested`, `UpdateRequested`, and `CompleteRequested`. `MvcTaskController` handles those events, reads the View's input properties and selection, invokes `ITaskService`, and calls the View's display methods. The View contains no task-domain operations and does not reference the repository or application service.

This is an explicit Controller-mediated WPF variant. It is not the original Smalltalk MVC object lifecycle and is not ASP.NET Core web MVC.

## MVP variant

`MvpTaskView` implements `IMvpTaskView` as a Passive View. It exposes user input, current selection, and semantic events. `MvpTaskPresenter` owns the presentation decisions, invokes the same `ITaskService`, and explicitly tells the View what to render or place in the editor. The View has no service dependency and contains no task-management decisions.

The selected MVP variant is **Passive View**. It should not be generalized to Supervising Controller MVP, which permits more display synchronization or simple presentation work to remain in the View.

## MVVM variant

`TaskWorkspaceViewModel` implements `INotifyPropertyChanged` and exposes an `ObservableCollection<TaskDto>`, bindable state, a task filter, and `ICommand` properties. `MvvmTaskView` binds its controls to those properties and commands. The ViewModel has no reference to WPF controls or the View.

The ViewModel uses a small in-project `RelayCommand` implementation to avoid an external MVVM package dependency. WPF binding and command support are part of the chosen framework implementation and are not a guarantee of every MVVM framework.

## Controlled elements

| Element | Held constant across tabs |
|---|---|
| UI framework | WPF |
| Runtime | .NET 10 |
| Domain entity | `TaskItem` |
| Use-case/service contract | `ITaskService` |
| Repository type | In-memory repository |
| Initial data | Same three seeded records |
| User operations | Display, add, edit, complete, filter |
| Visible fields | Title, notes, status |
| Validation | Required title; title <= 120 characters; notes <= 500 characters |

## Known differences and residual confounds

1. The visual controls are laid out similarly, but code-behind event forwarding is explicit in MVC/MVP while MVVM uses declarative bindings. This is an intentional expression of the patterns, not identical presentation code.
2. The MVVM version uses WPF's property binding/command infrastructure; MVC and MVP do not use ViewModel binding for their task interaction flows.
3. MVC and MVP have event-based view contracts; the ViewModel exposes properties and commands.
4. WPF is particularly suitable for demonstrating MVVM. The fact that WPF supports binding is part of the context, not evidence that MVVM is universally better.
5. No UI automation, benchmark, or long-running maintainability experiment is included in this first version.

## Valid conclusions

The demonstrator can support qualitative observations about responsibility allocation, explicit versus binding-mediated communication, and how the same application service is accessed by each presentation pattern. It cannot support claims about productivity, production maintainability, or runtime performance without a separate controlled study.
