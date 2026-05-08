const	ACCOUNT_NO = "0387705516";
const QR_BANK = {
	accountNo: ACCOUNT_NO,
	bankId: "MB",
	accountName: "NGUYEN PHI HUNG",
};
// Generate QR code URL with VietQR API
const generateQrCodeUrl = (amount, description) => {
	return "https://img.vietqr.io/image/${QR_BANK.bankId}-${QR_BANK.accountNo}-compact2.png?accountName=${encodeURIComponent(QR_BANK.accountName)}";
};