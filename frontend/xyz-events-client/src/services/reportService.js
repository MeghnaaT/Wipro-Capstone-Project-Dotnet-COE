import axiosClient from '../api/axiosClient';

export const reportService = {
  async getSummary() {
    const { data } = await axiosClient.get('/reports/summary');
    return data;
  },
  async getAdminDashboard() {
    const { data } = await axiosClient.get('/reports/admin-dashboard');
    return data;
  },
  async getOrganiserDashboard() {
    const { data } = await axiosClient.get('/reports/organiser-dashboard');
    return data;
  },
  async getParticipantDashboard() {
    const { data } = await axiosClient.get('/reports/participant-dashboard');
    return data;
  },
  async getDetailedReport(params = {}) {
    const { data } = await axiosClient.get('/reports/detailed', { params });
    return data;
  },
  async exportCsv(params = {}) {
    const response = await axiosClient.get('/reports/export-csv', {
      params,
      responseType: 'blob',
    });
    const url = window.URL.createObjectURL(new Blob([response.data], { type: 'text/csv' }));
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', `xyz-events-${params.reportType || 'participants'}-report.csv`);
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);
  },
};
