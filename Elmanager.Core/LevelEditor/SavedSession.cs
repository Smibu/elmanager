using System.Collections.Generic;

namespace Elmanager.LevelEditor;

public sealed record SavedSession(List<OpenTab> Tabs, SavedLayout Layout);
