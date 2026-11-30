using System.Text.Json;
using LoanCalculator.Core.Models;

namespace LoanCalculator.Core.Services
{
    /// <summary>
    /// Persists the user's named loans in one file, <c>savedloans.json</c>.
    /// </summary>
    /// <remarks>
    /// Every read-modify-write goes through one <see cref="SemaphoreSlim"/> and the file is replaced
    /// by writing a temp file and moving it over, so two quick saves queue rather than interleave —
    /// the failure that corrupted <c>namevaluedata.json</c> (see CLAUDE.md). A file that will not
    /// parse is treated as empty and overwritten by the next save, so it can never crash a launch.
    /// </remarks>
    public class SavedLoanStore
    {
        /// <summary>Loans a non-premium user may keep.</summary>
        public const int FreeLimit = 2;

        private readonly string _filePath;
        private readonly SemaphoreSlim _gate = new(1, 1);

        public SavedLoanStore(string filePath) => _filePath = filePath;

        public static bool CanSaveAnother(int currentCount, bool isPremium) =>
            isPremium || currentCount < FreeLimit;

        public async Task<IReadOnlyList<SavedLoan>> LoadAsync()
        {
            await _gate.WaitAsync().ConfigureAwait(false);
            try { return (await ReadAsync().ConfigureAwait(false)).OrderByDescending(l => l.SavedOn).ToList(); }
            finally { _gate.Release(); }
        }

        /// <summary>Adds the loan, or replaces the one with the same <see cref="SavedLoan.Id"/>.</summary>
        public Task UpsertAsync(SavedLoan loan) => MutateAsync(list =>
        {
            var i = list.FindIndex(l => l.Id == loan.Id);
            if (i >= 0) list[i] = loan; else list.Add(loan);
        });

        public Task DeleteAsync(Guid id) => MutateAsync(list => list.RemoveAll(l => l.Id == id));

        public Task RenameAsync(Guid id, string name) => MutateAsync(list =>
        {
            var loan = list.FirstOrDefault(l => l.Id == id);
            if (loan != null) loan.Name = name;
        });

        private async Task MutateAsync(Action<List<SavedLoan>> change)
        {
            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                var list = await ReadAsync().ConfigureAwait(false);
                change(list);

                var tmp = _filePath + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(list)).ConfigureAwait(false);
                File.Move(tmp, _filePath, overwrite: true);
            }
            finally { _gate.Release(); }
        }

        private async Task<List<SavedLoan>> ReadAsync()
        {
            try
            {
                if (!File.Exists(_filePath)) return new List<SavedLoan>();
                var json = await File.ReadAllTextAsync(_filePath).ConfigureAwait(false);
                return JsonSerializer.Deserialize<List<SavedLoan>>(json) ?? new List<SavedLoan>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SavedLoanStore] unreadable savedloans.json, treating as empty: {ex.Message}");
                return new List<SavedLoan>();
            }
        }
    }
}
