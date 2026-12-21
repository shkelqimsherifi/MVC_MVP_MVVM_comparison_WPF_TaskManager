# Manual UI test plan

Run the same sequence independently in each tab (MVC, MVP — Passive View, MVVM).

## Baseline

- [ ] Launch the app and open the tab.
- [ ] Confirm the same three initial tasks are visible.
- [ ] Confirm one task is Completed and two are Active.
- [ ] Select each filter and confirm All = 3, Active = 2, Completed = 1.

## Add

- [ ] Enter title `Pattern test task` and notes `Created during manual verification`.
- [ ] Click Add.
- [ ] Confirm the new task appears and the active count increases by one.
- [ ] Try adding a title containing only spaces; confirm a validation message is displayed and no task is added.

## Edit

- [ ] Select `Pattern test task`.
- [ ] Change its title to `Pattern test task — edited` and update its notes.
- [ ] Click Update selected.
- [ ] Confirm the edited values appear in the list.

## Complete

- [ ] Select the edited task.
- [ ] Click Complete selected.
- [ ] Change the filter to Completed.
- [ ] Confirm the task appears as Completed and is absent from Active.

## Isolation

- [ ] Repeat the flow in the other two tabs.
- [ ] Confirm that actions in one tab do not change the initial data or result set in the other tabs.

## Record

- [ ] Record the Windows edition, .NET SDK/runtime version, machine configuration, and application build.
- [ ] Record actual failures, error messages, and any deviations.
- [ ] Do not turn manual observations into performance claims.
