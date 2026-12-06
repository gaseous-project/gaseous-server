using gaseous_server.Classes;

namespace gaseous_server.ProcessQueue.Plugins
{
    /// <summary>
    /// Represents a plugin task for scanning game libraries in the process queue.
    /// </summary>
    public class LibraryScan : ITaskPlugin
    {
        /// <inheritdoc/>
        public QueueItemType ItemType => QueueItemType.LibraryScan;

        /// <inheritdoc/>
        public object? Data { get; set; }

        /// <inheritdoc/>
        public required QueueProcessor.QueueItem ParentQueueItem { get; set; }

        /// <inheritdoc/>
        public async Task Execute()
        {
            Logging.LogKey(Logging.LogType.Debug, Logging.LogMessage.timered_event_starting_library_scanners);

            // get all libraries
            if (ParentQueueItem.SubTasks == null || ParentQueueItem.SubTasks.Count == 0)
            {
                List<GameLibrary.LibraryItem> libraries = await GameLibrary.GetLibraries();

                // process each library
                foreach (GameLibrary.LibraryItem library in libraries)
                {
                    Guid childCorrelationId = await ParentQueueItem.AddSubTask(
                        QueueItemSubTasks.LibraryScanWorker,
                        library.Name,
                        library,
                        true);
                    Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_queuing_library_for_scanning_with_correlation_id, new[] { library.Name, childCorrelationId.ToString() });
                }
            }
        }

        /// <summary>
        /// Represents a subtask worker for scanning a specific game library.
        /// </summary>
        public class SubTaskLibraryScanWorker : ITaskPlugin.ISubTaskItem
        {
            /// <inheritdoc/>
            public QueueItemSubTasks SubTaskType => QueueItemSubTasks.LibraryScanWorker;

            /// <inheritdoc/>
            public object? Data { get; set; }

            /// <inheritdoc/>
            public required QueueProcessor.QueueItem.SubTask ParentSubTaskItem { get; set; }

            /// <inheritdoc/>
            public async Task Execute()
            {
                ParentSubTaskItem.AllowConcurrentExecution = true;
                CallContext.SetData("CallingProcess", ParentSubTaskItem.TaskName + " - " + ((GameLibrary.LibraryItem)ParentSubTaskItem.Settings).Name);
                Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.libraryscan_scanning_library, new[] { ParentSubTaskItem.TaskName });
                ImportGame importLibraryScan = new ImportGame(ParentSubTaskItem);
                await importLibraryScan.LibrarySpecificScan((GameLibrary.LibraryItem)ParentSubTaskItem.Settings);
            }
        }
    }
}