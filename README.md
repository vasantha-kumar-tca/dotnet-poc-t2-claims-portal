# ClaimTrack — Claims & Denials Tracker

ClaimTrack is a proof-of-concept application for tracking medical claims, payer denials and accounts receivable. Billers work a queue of claims and update their status. Supervisors manage payers, review denial trends and export reports.

> **Status:** Planning. Details will be added as the project takes shape.

## Features

- **Claims work queue:** billers see their claims in a list, open a claim's details and update its status.
- **Denials:** record a payer denial against a claim and file an appeal.
- **Payer admin:** list, create and edit payers.
- **Claims grid:** browse all claims page by page.
- **Reports:** denial and A/R reports with charts, exportable to Excel and PDF.
- **Sign-in and roles:** Billers and Supervisors each see only the actions their role allows.

## Technology

- **Backend:** ASP.NET Core (MVC and Web API), C#
- **Data:** SQL Server, EF Core, Dapper
- **Frontend:** Angular, jQuery, DevExtreme, Chart.js

## Documentation

Technical specification and test plan will live in [`/docs`](docs/).
