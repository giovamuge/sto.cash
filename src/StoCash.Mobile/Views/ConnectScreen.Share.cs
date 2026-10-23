using StoCash.Domain.Notifications;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;

namespace StoCash.Mobile.Views;

/// <summary>The filter file, handed to the share sheet.</summary>
internal sealed partial class ConnectScreen
{
	private async Task ShareFilterAsync(Guid sourceId)
	{
		var filter = await model.Api.GetSourceFilterAsync(sourceId);
		if (filter is null)
		{
			Render("common.genericError");
			return;
		}

		var path = System.IO.Path.Combine(FileSystem.CacheDirectory, "stocash-filter.xml");
		await File.WriteAllTextAsync(path, filter);
		await Share.Default.RequestAsync(
			new ShareFileRequest
			{
				Title = Strings.Web("connect.filter.gmail.downloadButton"),
				File = new ShareFile(path, "application/xml"),
			}
		);
	}
}
