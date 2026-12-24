from django.utils.translation import gettext_lazy as _
from pretix.base.plugins import PluginConfig

from . import __version__


class PluginApp(PluginConfig):
    default = True
    name = "pretix_stocash"
    verbose_name = "sto.cash"

    class PretixPluginMeta:
        name = "sto.cash"
        author = "sto.cash"
        version = __version__
        category = "PAYMENT"
        description = _(
            "Bank transfer: the order is paid when sto.cash sees the transfer arrive."
        )
        visible = True

    def ready(self):
        from . import signals  # noqa: F401
