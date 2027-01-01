# Legacy Courier input needed

The assignment describes a separate trainer-provided Xamarin.Forms 5 repository named `apexpost-courier-legacy`. It was not accessible when the Week 10 implementation draft was prepared. The existing `ApexPost.Courier` in the ApexPost master repository is already a previous-week .NET MAUI application and is not the supplied legacy project.

Do not fabricate the Part D inventory or package/version audit from the brief alone. Once the actual source is available:

1. Preserve the source in a legacy folder; make the assessment BEFORE editing. Count pages, view models and API calls with `git grep` and inspect all project files.
2. Create `week10-ua-automated`, install/run the Upgrade Assistant against the supplied solution, preserving unchanged output, diff and genuine logs.
3. Build the automated result and retain genuine error/warning counts.
4. Convert a separate single-project MAUI 10 app by hand, preserve the six deliveries and behavior, implement the three injected platform services, replace messaging, and build Android.
5. Record the actual source paths, command counts, DI lifetimes and comparison in MIGRATION-ASSESSMENT.md and WEEK10-DESIGN.md. Do not substitute this blocker note for the assessed migration deliverables.
