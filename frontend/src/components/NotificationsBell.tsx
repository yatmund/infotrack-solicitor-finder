import { useState } from 'react';
import Alert from '@mui/material/Alert';
import Badge from '@mui/material/Badge';
import Box from '@mui/material/Box';
import Divider from '@mui/material/Divider';
import IconButton from '@mui/material/IconButton';
import ListItemText from '@mui/material/ListItemText';
import Menu from '@mui/material/Menu';
import MenuItem from '@mui/material/MenuItem';
import Snackbar from '@mui/material/Snackbar';
import Typography from '@mui/material/Typography';
import NotificationsIcon from '@mui/icons-material/Notifications';
import NotificationsActiveIcon from '@mui/icons-material/NotificationsActive';
import { useNewSolicitorAlerts } from '../hooks/useNewSolicitorAlerts';

/** Header bell showing live "new solicitor" alerts: badge + dropdown history + toast. */
export function NotificationsBell() {
  const { alerts, unread, latest, markAllRead } = useNewSolicitorAlerts();
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [dismissedKey, setDismissedKey] = useState<string | null>(null);

  const openMenu = (event: React.MouseEvent<HTMLElement>) => {
    setAnchor(event.currentTarget);
    markAllRead();
  };

  // Toast follows the latest live alert; closing it remembers that alert so it doesn't reopen.
  const toastOpen = latest !== null && latest.detectedAt !== dismissedKey;
  const dismissToast = () => {
    if (latest) {
      setDismissedKey(latest.detectedAt);
    }
  };

  return (
    <>
      <IconButton color={unread > 0 ? 'primary' : 'default'} onClick={openMenu} aria-label="New-solicitor notifications">
        <Badge badgeContent={unread} color="error">
          {unread > 0 ? <NotificationsActiveIcon /> : <NotificationsIcon />}
        </Badge>
      </IconButton>

      <Menu
        anchorEl={anchor}
        open={Boolean(anchor)}
        onClose={() => setAnchor(null)}
        slotProps={{ paper: { sx: { width: 360, maxHeight: 440 } } }}
      >
        <Box sx={{ px: 2, py: 1 }}>
          <Typography variant="subtitle2">New solicitors</Typography>
        </Box>
        <Divider />
        {alerts.length === 0 ? (
          <MenuItem disabled>
            <ListItemText
              primary="No new solicitors yet"
              secondary="You'll be alerted when the monitor finds one."
            />
          </MenuItem>
        ) : (
          alerts.flatMap((alert) =>
            alert.newSolicitors.map((solicitor, index) => (
              <MenuItem
                key={`${alert.detectedAt}-${solicitor.location}-${solicitor.name}-${index}`}
                onClick={() => setAnchor(null)}
              >
                <ListItemText
                  primary={`${solicitor.name} — ${solicitor.location}`}
                  secondary={new Date(alert.detectedAt).toLocaleString()}
                />
              </MenuItem>
            )),
          )
        )}
      </Menu>

      <Snackbar
        open={toastOpen}
        autoHideDuration={6000}
        onClose={dismissToast}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
      >
        <Alert severity="info" variant="filled" onClose={dismissToast}>
          {latest ? `${latest.newSolicitors.length} new solicitor(s) found` : ''}
        </Alert>
      </Snackbar>
    </>
  );
}
