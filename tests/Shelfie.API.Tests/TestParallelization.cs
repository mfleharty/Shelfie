// ApiFactory passes its settings to the API through process-wide environment variables, so two test
// classes hosting the API at once would share one database. Run the classes one after another.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
