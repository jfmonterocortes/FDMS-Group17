# FDMS – Group 17

SENG3020 Advanced Software Quality – Flight Data Management System.

Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes

- `main`: tested releases. `develop`: integration. Work on a branch and open a pull request into `develop`.
- A failed test step gets an issue from the **Bug (failed test)** template, with a severity label (`high`, `medium`, `low`) and a sub-system label (`ats`, `gt`, `db`, `gui`). The fix's pull request says `Fixes #n`, and `#n` goes in the Final Report.
- GitHub Actions runs `dotnet test` on every pull request.
