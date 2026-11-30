window.billow = {
  confirm: (msg) => window.confirm(msg),
  permission: () => ('Notification' in window) ? Notification.permission : 'unsupported',
  requestNotifications: async () => {
    if (!('Notification' in window)) return 'unsupported';
    return await Notification.requestPermission();
  },
  // tag includes the date, so each alert fires at most once per day
  notify: async (title, body, tag) => {
    if (!('Notification' in window) || Notification.permission !== 'granted') return false;
    if (localStorage.getItem('billow.n.' + tag)) return false;
    localStorage.setItem('billow.n.' + tag, '1');
    const reg = navigator.serviceWorker ? await navigator.serviceWorker.getRegistration() : null;
    if (reg) reg.showNotification(title, { body, icon: 'icon-192.png', tag });
    else new Notification(title, { body, tag });
    return true;
  }
};
